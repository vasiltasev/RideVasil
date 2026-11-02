using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Controllers
{
    // The current user's block list
    [ApiController]
    [Route("api/blocks")]
    [Authorize]
    public class BlocksController : ControllerBase
    {
        private readonly IBlockService _blockService;

        public BlocksController(IBlockService blockService)
        {
            _blockService = blockService;
        }

        private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // GET api/blocks - people I blocked
        [HttpGet]
        public async Task<IActionResult> GetMine() => Ok(await _blockService.GetMyBlocksAsync(UserId));

        // POST api/blocks/{userId}
        [HttpPost("{userId:guid}")]
        public async Task<IActionResult> Block(Guid userId)
        {
            await _blockService.BlockAsync(UserId, userId);
            return NoContent();
        }

        // DELETE api/blocks/{userId}
        [HttpDelete("{userId:guid}")]
        public async Task<IActionResult> Unblock(Guid userId)
        {
            await _blockService.UnblockAsync(UserId, userId);
            return NoContent();
        }
    }
}
