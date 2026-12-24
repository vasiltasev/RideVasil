using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RideVasil.Services.DTOs.Demo;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("api/[controller]")]
    public class DemoController : ControllerBase
    {
        private readonly IDemoService _demoService;

        public DemoController(IDemoService demoService)
        {
            _demoService = demoService;
        }

        // GET: api/demo - is the demo on, which accounts and routes does it have
        [HttpGet]
        public async Task<ActionResult<DemoInfoResponse>> GetInfo()
        {
            return Ok(await _demoService.GetInfoAsync());
        }

        // POST: api/demo/login - log in as "ana" or "marko" without a password
        [HttpPost("login")]
        [EnableRateLimiting(RateLimitPolicies.Login)]
        public async Task<ActionResult<LoginResponse>> Login([FromBody] DemoLoginRequest request)
        {
            return Ok(await _demoService.LoginAsync(request.Account));
        }
    }
}
