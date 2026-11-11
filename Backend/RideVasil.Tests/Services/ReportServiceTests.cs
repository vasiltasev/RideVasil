using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Reports;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;

namespace RideVasil.Tests.Services
{
    // Unit tests for ReportService: users reporting users, and admins closing those reports.
    public class ReportServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IUserReportRepository _reports = Substitute.For<IUserReportRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly IAdminRepository _adminRepository = Substitute.For<IAdminRepository>();
        private readonly INotificationService _notifications = Substitute.For<INotificationService>();
        private readonly ReportService _service;

        private readonly Guid _me = Guid.NewGuid();
        private readonly Guid _adminId = Guid.NewGuid();

        public ReportServiceTests()
        {
            _service = new ReportService(_reports, _users, _adminRepository, _notifications, _clock);
        }

        private User StoredUser(UserRole role = UserRole.User, bool deleted = false)
        {
            var user = new User { Id = Guid.NewGuid(), Name = "Marko", LastName = "Stojanov", Role = role, IsDeleted = deleted };
            _users.GetByIdAsync(user.Id).Returns(user);
            return user;
        }

        // ------------------------------------------------------------------ reporting a user

        [Fact]
        public async Task A_report_is_saved_as_open()
        {
            var marko = StoredUser();

            await _service.CreateAsync(_me, new CreateReportRequest { ReportedUserId = marko.Id, Reason = ReportReason.UnsafeDriving, Comment = "  Drove 160 km/h  " });

            await _reports.Received(1).AddAsync(Arg.Is<UserReport>(r =>
                r.ReporterId == _me && r.ReportedUserId == marko.Id && r.Reason == ReportReason.UnsafeDriving &&
                r.Comment == "Drove 160 km/h" && r.Status == ReportStatus.Open && r.CreatedAt == _clock.GetUtcNow().UtcDateTime));
        }

        [Fact]
        public async Task A_blank_comment_is_saved_as_no_comment()
        {
            var marko = StoredUser();

            await _service.CreateAsync(_me, new CreateReportRequest { ReportedUserId = marko.Id, Reason = ReportReason.NoShow, Comment = "   " });

            await _reports.Received(1).AddAsync(Arg.Is<UserReport>(r => r.Comment == null));
        }

        [Fact]
        public async Task The_reason_must_be_one_of_the_list()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me,
                new CreateReportRequest { ReportedUserId = Guid.NewGuid(), Reason = (ReportReason)99 }));
            Assert.Equal("Please choose a reason", ex.Message);
        }

        [Fact]
        public async Task The_comment_can_be_at_most_500_characters()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me,
                new CreateReportRequest { ReportedUserId = Guid.NewGuid(), Reason = ReportReason.Scam, Comment = new string('x', 501) }));
            Assert.Equal("The comment can be at most 500 characters", ex.Message);
        }

        [Fact]
        public async Task Other_needs_a_description()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me,
                new CreateReportRequest { ReportedUserId = Guid.NewGuid(), Reason = ReportReason.Other }));
            Assert.Equal("Please describe what happened", ex.Message);
        }

        [Fact]
        public async Task You_cant_report_yourself()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me,
                new CreateReportRequest { ReportedUserId = _me, Reason = ReportReason.Scam }));
            Assert.Equal("You can't report yourself", ex.Message);
        }

        [Theory]
        [InlineData("unknown")]
        [InlineData("admin")]
        [InlineData("deleted")]
        public async Task Only_active_normal_users_can_be_reported(string kind)
        {
            var targetId = kind switch
            {
                "admin" => StoredUser(UserRole.Admin).Id,
                "deleted" => StoredUser(deleted: true).Id,
                _ => Guid.NewGuid()
            };

            var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(_me,
                new CreateReportRequest { ReportedUserId = targetId, Reason = ReportReason.Scam }));
            Assert.Equal("User not found", ex.Message);
        }

        [Fact]
        public async Task You_can_have_one_open_report_per_user()
        {
            var marko = StoredUser();
            _reports.HasOpenReportAsync(_me, marko.Id).Returns(true);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me,
                new CreateReportRequest { ReportedUserId = marko.Id, Reason = ReportReason.Scam }));

            Assert.Equal("You already reported this user. Our team will review it.", ex.Message);
            await _reports.DidNotReceive().AddAsync(Arg.Any<UserReport>());
        }

        [Fact]
        public async Task A_double_click_gives_the_same_friendly_message()
        {
            // both clicks passed the check, the database's unique index stops the second one
            var marko = StoredUser();
            _reports.AddAsync(Arg.Any<UserReport>()).ThrowsAsync(new DbUpdateException("unique index"));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me,
                new CreateReportRequest { ReportedUserId = marko.Id, Reason = ReportReason.Scam }));

            Assert.Equal("You already reported this user. Our team will review it.", ex.Message);
        }

        // ------------------------------------------------------------------ admins closing reports

        private UserReportRow StoredReport(ReportReason reason = ReportReason.NoShow)
        {
            var row = new UserReportRow
            {
                Report = new UserReport { Id = Guid.NewGuid(), ReporterId = _me, ReportedUserId = Guid.NewGuid(), Reason = reason, Status = ReportStatus.Open },
                ReporterName = " Ana Petrova ",
                ReporterEmail = "ana@example.com",
                ReportedUserName = "Marko Stojanov ",
                ReportedUserEmail = "marko@example.com"
            };
            _reports.GetRowAsync(row.Report.Id).Returns(row);
            _reports.TryCloseAsync(row.Report.Id, Arg.Any<ReportStatus>(), _adminId, Arg.Any<string?>()).Returns(true);
            return row;
        }

        [Fact]
        public async Task Resolving_thanks_the_reporter_and_logs_it()
        {
            var row = StoredReport();

            await _service.CloseAsync(_adminId, row.Report.Id, new CloseReportRequest { Status = ReportStatus.Resolved, Note = "  warned him  " });

            await _reports.Received(1).TryCloseAsync(row.Report.Id, ReportStatus.Resolved, _adminId, "warned him");
            // a neutral thank-you that never says what was done
            await _notifications.Received(1).NotifyAsync(Arg.Is<IEnumerable<Guid>>(ids => ids.Single() == _me),
                NotificationTypes.ReportReviewed, "Thanks for your report about Marko Stojanov. Our team has reviewed it.", null, null);
            await _adminRepository.Received(1).AddAuditAsync(Arg.Is<AdminAuditLog>(log =>
                log.Action == AdminActions.ResolveReport && log.TargetType == "User" && log.TargetId == row.Report.ReportedUserId &&
                log.Details == "Report by Ana Petrova about Marko Stojanov (NoShow) - note: warned him"));
        }

        [Fact]
        public async Task Dismissing_without_a_note_is_logged_as_dismissed()
        {
            var row = StoredReport();

            await _service.CloseAsync(_adminId, row.Report.Id, new CloseReportRequest { Status = ReportStatus.Dismissed, Note = " " });

            await _reports.Received(1).TryCloseAsync(row.Report.Id, ReportStatus.Dismissed, _adminId, null);
            await _adminRepository.Received(1).AddAuditAsync(Arg.Is<AdminAuditLog>(log =>
                log.Action == AdminActions.DismissReport && log.Details == "Report by Ana Petrova about Marko Stojanov (NoShow)"));
        }

        [Fact]
        public async Task A_long_note_is_cut_to_500_characters()
        {
            var row = StoredReport();

            await _service.CloseAsync(_adminId, row.Report.Id, new CloseReportRequest { Status = ReportStatus.Resolved, Note = new string('n', 600) });

            await _reports.Received(1).TryCloseAsync(row.Report.Id, ReportStatus.Resolved, _adminId, new string('n', 500));
        }

        [Fact]
        public async Task A_report_cant_be_closed_back_to_open()
        {
            var row = StoredReport();

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CloseAsync(_adminId, row.Report.Id, new CloseReportRequest { Status = ReportStatus.Open }));
            Assert.Equal("A report can be resolved or dismissed", ex.Message);
        }

        [Fact]
        public async Task Closing_an_unknown_report_says_not_found()
        {
            var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.CloseAsync(_adminId, Guid.NewGuid(), new CloseReportRequest { Status = ReportStatus.Resolved }));
            Assert.Equal("Report not found", ex.Message);
        }

        [Fact]
        public async Task A_report_closed_by_another_admin_meanwhile_isnt_closed_twice()
        {
            var row = StoredReport();
            _reports.TryCloseAsync(row.Report.Id, Arg.Any<ReportStatus>(), _adminId, Arg.Any<string?>()).Returns(false);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CloseAsync(_adminId, row.Report.Id, new CloseReportRequest { Status = ReportStatus.Resolved }));

            Assert.Equal("This report was already closed", ex.Message);
            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
            await _adminRepository.DidNotReceive().AddAuditAsync(Arg.Any<AdminAuditLog>());
        }

        // ------------------------------------------------------------------ the admin list

        [Theory]
        [InlineData(0, 0, 1, 20)]
        [InlineData(-1, 1000, 1, 100)]
        [InlineData(2, 10, 2, 10)]
        public async Task The_report_list_pages_sensibly(int page, int pageSize, int expectedPage, int expectedSize)
        {
            _reports.SearchAsync(default, default, default, default).ReturnsForAnyArgs((new List<UserReportRow>(), 0));

            var result = await _service.GetReportsAsync(ReportStatus.Open, "marko", page, pageSize);

            Assert.Equal(expectedPage, result.Page);
            Assert.Equal(expectedSize, result.PageSize);
            await _reports.Received(1).SearchAsync(ReportStatus.Open, "marko", expectedPage, expectedSize);
        }

        [Fact]
        public async Task The_report_list_trims_names_and_keeps_the_counts()
        {
            var row = StoredReport();
            row.SharedRides = 2;
            row.ReportsAboutUser = 3;
            _reports.SearchAsync(default, default, default, default).ReturnsForAnyArgs((new List<UserReportRow> { row }, 1));

            var item = Assert.Single((await _service.GetReportsAsync(null, null, 1, 20)).Items);

            Assert.Equal("Ana Petrova", item.ReporterName);
            Assert.Equal("Marko Stojanov", item.ReportedUserName);
            Assert.Equal(2, item.SharedRides);
            Assert.Equal(3, item.ReportsAboutUser);
        }

        [Fact]
        public async Task The_open_count_comes_from_the_database()
        {
            _reports.CountOpenAsync().Returns(4);

            Assert.Equal(4, await _service.CountOpenAsync());
        }
    }
}
