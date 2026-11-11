using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Interfaces;
using System.Security.Claims;

namespace RideVasil.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IWebHostEnvironment _environment;
        private readonly IAccountEmailService _accountEmailService;

        public UsersController(IUserService userService, IWebHostEnvironment environment, IAccountEmailService accountEmailService)
        {
            _accountEmailService = accountEmailService;
            _userService = userService;
            _environment = environment;
        }

        // POST: api/users/register
        [HttpPost("register")]
        public async Task<ActionResult<UserResponse>> Register([FromBody] UserRegisterRequest request)
        {
            await _userService.RegisterAsync(request);

            var user = await _userService.GetByEmailAsync(request.Email);

            return Ok(user);
        }



        // POST: api/users/login
        [HttpPost("login")]
        [EnableRateLimiting(RateLimitPolicies.Login)]
        public async Task<ActionResult<LoginResponse>> Login([FromBody] UserLoginRequest request)
        {
            var response = await _userService.LoginAsync(request);

            if (response == null)
                return Unauthorized("Invalid credentials");

            return Ok(response);
        }

        // POST: api/users/confirm-email - the link from the "Confirm your email" message
        [HttpPost("confirm-email")]
        [EnableRateLimiting(RateLimitPolicies.EmailLinks)]
        public async Task<ActionResult<MessageResponse>> ConfirmEmail([FromBody] ConfirmEmailRequest request)
        {
            await _accountEmailService.ConfirmEmailAsync(request.Token);

            return Ok(new MessageResponse { Message = "Your email is confirmed. You can now create rides and request seats." });
        }

        // POST: api/users/send-confirmation - the "Resend email" button (signed in, email not confirmed yet)
        [Authorize]
        [HttpPost("send-confirmation")]
        [EnableRateLimiting(RateLimitPolicies.EmailLinks)]
        public async Task<ActionResult<MessageResponse>> SendConfirmation()
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var message = await _accountEmailService.ResendConfirmationAsync(userId);

            return Ok(new MessageResponse { Message = message });
        }

        // POST: api/users/forgot-password - always the same answer, whether the email is registered or not
        [HttpPost("forgot-password")]
        [EnableRateLimiting(RateLimitPolicies.EmailLinks)]
        public async Task<ActionResult<MessageResponse>> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            await _accountEmailService.RequestPasswordResetAsync(request.Email);

            return Ok(new MessageResponse { Message = "If an account exists for that email, we sent a link to reset the password. Check your inbox and spam folder." });
        }

        // POST: api/users/reset-password - the link from the "Reset your password" message
        [HttpPost("reset-password")]
        [EnableRateLimiting(RateLimitPolicies.EmailLinks)]
        public async Task<ActionResult<MessageResponse>> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            await _accountEmailService.ResetPasswordAsync(request.Token, request.NewPassword);

            return Ok(new MessageResponse { Message = "Your password was changed. You can now log in with the new password." });
        }

        // POST: api/users/refresh - new login token from a refresh token (no Authorization header needed)
        [HttpPost("refresh")]
        public async Task<ActionResult<LoginResponse>> Refresh([FromBody] RefreshTokenRequest request)
        {
            var response = await _userService.RefreshAsync(request.RefreshToken);

            if (response == null)
                return Unauthorized("Invalid refresh token");

            return Ok(response);
        }

        // POST: api/users/logout - revokes the refresh token so it can't be used again
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
        {
            await _userService.LogoutAsync(request.RefreshToken);

            return NoContent();
        }

        [Authorize]
        [HttpPost("upload-profile-picture")]
        public async Task<IActionResult> UploadProfilePicture(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "File is required" });

            // only images, max 5 MB (uploads are served publicly from wwwroot)
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
                return BadRequest(new { message = "Please upload a JPG, PNG or WEBP image" });

            if (file.Length > 5 * 1024 * 1024)
                return BadRequest(new { message = "The image must be 5 MB or smaller" });

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);


            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            var url = $"/uploads/{fileName}";

            await _userService.UpdateProfilePictureAsync(userId, url);

            return Ok(new { profilePictureUrl = url });
        }

        // users and the admin account
        [Authorize(Policy = AuthPolicies.AnyAccount)]
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var user = await _userService.GetByIdAsync(userId);

            return Ok(user);
        }

        // POST: api/users/delete-account - a user closes their own account (password required)
        [Authorize]
        [HttpPost("delete-account")]
        public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var oldPicture = await _userService.DeleteMyAccountAsync(userId, request.Password);
            UploadedFiles.DeleteProfilePicture(_environment, oldPicture);

            return NoContent();
        }

        [Authorize(Policy = AuthPolicies.AnyAccount)]
        [HttpPut("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _userService.ChangePasswordAsync(userId, request);

            return Ok();
        }

        // GET: api/users/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var user = await _userService.GetByIdAsync(id);

            if (user == null)
                return NotFound();

            // public profile only: no email or phone for other users
            return Ok(PublicUserResponse.From(user));
        }
    }
}
