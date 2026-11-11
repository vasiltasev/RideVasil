using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;

namespace RideVasil.Tests.Services
{
    // Unit tests for AdminService: removing admins and suspending users.
    //
    // AdminService talks to the database only through repository INTERFACES. Here every
    // interface is replaced by a MOCK (a fake made by NSubstitute), so no database is needed:
    //   - users.GetByIdAsync(id).Returns(user)     -> "when asked for this id, answer with this user"
    //   - users.Received(1).UpdateAsync(user)       -> "check it was saved exactly once"
    //   - users.DidNotReceive().UpdateAsync(...)    -> "check nothing was saved"
    //
    // xUnit creates a NEW instance of this class for every test, so each test gets fresh mocks.
    public class AdminServiceTests
    {
        private readonly IAdminRepository _adminRepository = Substitute.For<IAdminRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
        private readonly AdminService _service;

        // the admin who is doing the action in each test
        private readonly Guid _currentAdminId = Guid.NewGuid();

        public AdminServiceTests()
        {
            _service = new AdminService(
                _adminRepository,
                _users,
                Substitute.For<IRideRepository>(),
                Substitute.For<IRideRequestRepository>(),
                _refreshTokens,
                Substitute.For<INotificationService>(),
                Substitute.For<IAccountClosureService>(),
                Substitute.For<IWaitlistService>(),
                Substitute.For<IRealtimeNotifier>(),
                Substitute.For<IAccountEmailService>());
        }

        private static User Admin(string name, Guid? id = null) => new()
        {
            Id = id ?? Guid.NewGuid(),
            Name = name,
            LastName = "Admin",
            Email = $"{name.ToLowerInvariant()}@ridefixer.mk",
            Role = UserRole.Admin
        };

        private static User Member(string name = "Ana") => new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            LastName = "Petrova",
            Email = "ana@example.com",
            Role = UserRole.User
        };

        // ================================================================== removing admins

        [Fact]
        public async Task An_admin_cant_remove_themselves()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.RemoveAdminAsync(_currentAdminId, _currentAdminId));

            Assert.Equal("You can't remove your own admin account. Ask another admin to do it.", ex.Message);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task Removing_an_unknown_account_says_not_found()
        {
            // no setup: an unconfigured mock returns null, like a database that finds nothing
            await Assert.ThrowsAsync<NotFoundException>(
                () => _service.RemoveAdminAsync(_currentAdminId, Guid.NewGuid()));
        }

        [Fact]
        public async Task A_normal_user_cant_be_removed_as_an_admin()
        {
            var member = Member();
            _users.GetByIdAsync(member.Id).Returns(member);

            await Assert.ThrowsAsync<NotFoundException>(
                () => _service.RemoveAdminAsync(_currentAdminId, member.Id));
        }

        [Fact]
        public async Task The_last_admin_cant_be_removed()
        {
            var target = Admin("Bojana");
            _users.GetByIdAsync(target.Id).Returns(target);
            _users.CountActiveAdminsAsync().Returns(1);

            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.RemoveAdminAsync(_currentAdminId, target.Id));

            Assert.Equal("The last admin account can't be removed.", ex.Message);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task The_main_admin_cant_be_removed()
        {
            // the main admin is the oldest one: first in the list
            var main = Admin("Main");
            var current = Admin("Current", _currentAdminId);
            _users.GetByIdAsync(main.Id).Returns(main);
            _users.CountActiveAdminsAsync().Returns(2);
            _users.GetActiveAdminsAsync().Returns(new List<User> { main, current });

            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.RemoveAdminAsync(_currentAdminId, main.Id));

            Assert.Equal("The main admin account can't be removed.", ex.Message);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task Removing_another_admin_closes_their_account_and_logs_it()
        {
            var main = Admin("Main");
            var current = Admin("Current", _currentAdminId);
            var target = Admin("Bojana");
            _users.GetByIdAsync(target.Id).Returns(target);
            _users.CountActiveAdminsAsync().Returns(3);
            _users.GetActiveAdminsAsync().Returns(new List<User> { main, current, target });

            await _service.RemoveAdminAsync(_currentAdminId, target.Id);

            // the account is closed, its email freed up, the name kept for the audit log
            Assert.True(target.IsDeleted);
            Assert.Equal($"deleted-{target.Id:N}@deleted.ridefixer", target.Email);
            Assert.Equal("Bojana", target.Name);

            // it was saved, the admin was logged out everywhere, and the audit log has an entry
            await _users.Received(1).UpdateAsync(target);
            await _refreshTokens.Received(1).RevokeAllForUserAsync(target.Id);
            await _adminRepository.Received(1).AddAuditAsync(Arg.Is<AdminAuditLog>(log =>
                log.Action == "RemoveAdmin" &&
                log.AdminId == _currentAdminId &&
                log.TargetId == target.Id &&
                log.Details.Contains("bojana@ridefixer.mk")));
        }

        // ================================================================== suspending users

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        [InlineData(366)]
        public async Task Suspension_length_must_be_1_to_365_days(int days)
        {
            var member = Member();
            _users.GetByIdAsync(member.Id).Returns(member);

            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.SuspendUserAsync(_currentAdminId, member.Id, "spam", days));

            Assert.Equal("Suspension length must be 1-365 days, or empty for 'until lifted'", ex.Message);
            Assert.False(member.IsSuspended);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task Suspending_for_3_days_sets_the_end_date_and_logs_the_user_out()
        {
            var member = Member();
            _users.GetByIdAsync(member.Id).Returns(member);

            await _service.SuspendUserAsync(_currentAdminId, member.Id, "late twice", 3);

            Assert.True(member.IsSuspended);
            Assert.NotNull(member.SuspendedUntil);
            // "about 3 days from now": allow a minute of difference for the time the test takes
            Assert.InRange(member.SuspendedUntil!.Value, DateTime.UtcNow.AddDays(3).AddMinutes(-1), DateTime.UtcNow.AddDays(3).AddMinutes(1));

            await _users.Received(1).UpdateAsync(member);
            await _refreshTokens.Received(1).RevokeAllForUserAsync(member.Id);
            await _adminRepository.Received(1).AddAuditAsync(Arg.Is<AdminAuditLog>(log =>
                log.Action == "SuspendUser" && log.Details.Contains("for 3 days") && log.Details.Contains("late twice")));
        }

        [Fact]
        public async Task Suspending_without_days_lasts_until_lifted()
        {
            var member = Member();
            _users.GetByIdAsync(member.Id).Returns(member);

            await _service.SuspendUserAsync(_currentAdminId, member.Id, null, null);

            Assert.True(member.IsSuspended);
            Assert.Null(member.SuspendedUntil);
            await _adminRepository.Received(1).AddAuditAsync(Arg.Is<AdminAuditLog>(log => log.Details.Contains("until lifted")));
        }

        [Fact]
        public async Task An_already_suspended_user_cant_be_suspended_again()
        {
            var member = Member();
            member.IsSuspended = true;
            _users.GetByIdAsync(member.Id).Returns(member);

            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.SuspendUserAsync(_currentAdminId, member.Id, null, 3));

            Assert.Equal("User is already suspended", ex.Message);
        }

        [Fact]
        public async Task Admin_accounts_cant_be_suspended()
        {
            var otherAdmin = Admin("Marko");
            _users.GetByIdAsync(otherAdmin.Id).Returns(otherAdmin);

            await Assert.ThrowsAsync<NotFoundException>(
                () => _service.SuspendUserAsync(_currentAdminId, otherAdmin.Id, null, 3));
        }
    }
}
