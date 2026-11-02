using RideVasil.Domain.Enums;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class BlockService : IBlockService
    {
        private readonly IUserBlockRepository _blockRepository;
        private readonly IUserRepository _userRepository;

        public BlockService(IUserBlockRepository blockRepository, IUserRepository userRepository)
        {
            _blockRepository = blockRepository;
            _userRepository = userRepository;
        }

        public async Task<List<BlockedUserResponse>> GetMyBlocksAsync(Guid userId)
        {
            var blocks = await _blockRepository.GetBlockedByAsync(userId);

            return blocks.Select(b => new BlockedUserResponse
            {
                UserId = b.BlockedId,
                Name = b.Blocked.Name,
                LastName = b.Blocked.LastName,
                ProfilePictureUrl = b.Blocked.ProfilePictureUrl,
                BlockedAt = b.CreatedAt
            }).ToList();
        }

        public async Task BlockAsync(Guid userId, Guid blockedUserId)
        {
            if (blockedUserId == userId)
                throw new BadRequestException("You can't block yourself");

            var target = await _userRepository.GetByIdAsync(blockedUserId);

            // the admin account and closed accounts can't be blocked
            if (target == null || target.Role != UserRole.User || target.IsDeleted)
                throw new NotFoundException("User not found");

            // rides you already share are not changed (only future searches, requests and accepts)
            await _blockRepository.AddAsync(userId, blockedUserId);
        }

        public async Task UnblockAsync(Guid userId, Guid blockedUserId)
        {
            await _blockRepository.RemoveAsync(userId, blockedUserId);
        }
    }
}
