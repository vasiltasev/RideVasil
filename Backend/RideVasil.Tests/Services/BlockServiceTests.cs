using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;

namespace RideVasil.Tests.Services
{
    // Unit tests for BlockService: "I don't want to ride with this person".
    public class BlockServiceTests
    {
        private readonly IUserBlockRepository _blocks = Substitute.For<IUserBlockRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly BlockService _service;

        private readonly Guid _me = Guid.NewGuid();

        public BlockServiceTests()
        {
            _service = new BlockService(_blocks, _users);
        }

        private User StoredUser(UserRole role = UserRole.User, bool deleted = false)
        {
            var user = new User { Id = Guid.NewGuid(), Name = "Marko", LastName = "Stojanov", Role = role, IsDeleted = deleted };
            _users.GetByIdAsync(user.Id).Returns(user);
            return user;
        }

        [Fact]
        public async Task Blocking_another_user_saves_the_block()
        {
            var marko = StoredUser();

            await _service.BlockAsync(_me, marko.Id);

            await _blocks.Received(1).AddAsync(_me, marko.Id);
        }

        [Fact]
        public async Task You_cant_block_yourself()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.BlockAsync(_me, _me));

            Assert.Equal("You can't block yourself", ex.Message);
            await _blocks.DidNotReceive().AddAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        }

        // unknown, admin and closed accounts all look the same from outside: "not found"
        [Theory]
        [InlineData("unknown")]
        [InlineData("admin")]
        [InlineData("deleted")]
        public async Task Only_active_normal_users_can_be_blocked(string kind)
        {
            var targetId = kind switch
            {
                "admin" => StoredUser(UserRole.Admin).Id,
                "deleted" => StoredUser(deleted: true).Id,
                _ => Guid.NewGuid()
            };

            var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.BlockAsync(_me, targetId));

            Assert.Equal("User not found", ex.Message);
            await _blocks.DidNotReceive().AddAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        }

        [Fact]
        public async Task Unblocking_removes_the_block()
        {
            var other = Guid.NewGuid();

            await _service.UnblockAsync(_me, other);

            await _blocks.Received(1).RemoveAsync(_me, other);
        }

        [Fact]
        public async Task My_block_list_shows_who_and_when()
        {
            var marko = StoredUser();
            var blockedAt = new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc);
            _blocks.GetBlockedByAsync(_me).Returns(new List<UserBlock>
            {
                new() { BlockerId = _me, BlockedId = marko.Id, Blocked = marko, CreatedAt = blockedAt }
            });

            var item = Assert.Single(await _service.GetMyBlocksAsync(_me));

            Assert.Equal(marko.Id, item.UserId);
            Assert.Equal("Marko", item.Name);
            Assert.Equal("Stojanov", item.LastName);
            Assert.Equal(blockedAt, item.BlockedAt);
        }
    }
}
