using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Features.Users.Commands.SetUserBlocked;
using MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetAllUsers;
using MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetUserById;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Modules.Identity.Services.Interfaces;
using MeetingRoomSystem.Modules.Identity.Features.Users.Commands.ChangeMyPassword;
using MeetingRoomSystem.Modules.Identity.Features.Users.Commands.UpdateMyProfile;
using MeetingRoomSystem.Modules.Identity.Features.Users.Commands.UpdateMyAvatar;

namespace MeetingRoomSystem.Modules.Identity.Controllers
{
    [Route("api/accounts")]
    [ApiController]
    public class AccountsController : ControllerBase
    {
        private readonly IAuthenticationService _authenticationService;
        private readonly IRegistrationService _registrationService;
        private readonly IPasswordResetService _passwordResetService;
        private readonly IValidator<RegisterDto> _registerValidator;
        private readonly IValidator<LoginDto> _loginValidator;
        private readonly IValidator<ResetPasswordRequest> _resetPasswordValidator;
        private readonly IMediator _mediator;

        public AccountsController(
            IAuthenticationService authenticationService,
            IRegistrationService registrationService,
            IPasswordResetService passwordResetService,
            IValidator<RegisterDto> registerValidator,
            IValidator<LoginDto> loginValidator,
            IValidator<ResetPasswordRequest> resetPasswordValidator,
            IMediator mediator)
        {
            _authenticationService = authenticationService;
            _registrationService = registrationService;
            _passwordResetService = passwordResetService;
            _registerValidator = registerValidator;
            _loginValidator = loginValidator;
            _resetPasswordValidator = resetPasswordValidator;
            _mediator = mediator;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto request)
        {
            await _registerValidator.ValidateAndThrowAsync(request);

            var response = await _registrationService.StartAsync(request);
            return Accepted(response);
        }

        [AllowAnonymous]
        [HttpPost("confirm-registration")]
        public async Task<IActionResult> ConfirmRegistration([FromBody] ConfirmRegistrationRequest request)
        {
            var result = await _registrationService.ConfirmAsync(request.Token);
            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("resend-confirmation")]
        public async Task<IActionResult> ResendConfirmation([FromBody] ResendConfirmationRequest request)
        {
            var result = await _registrationService.ResendAsync(request.Email);
            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto request)
        {
            await _loginValidator.ValidateAndThrowAsync(request);

            var response = await _authenticationService.LoginAsync(request);
            return Ok(response);
        }

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            await _passwordResetService.RequestAsync(request.Email);
            return Accepted();
        }

        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            await _resetPasswordValidator.ValidateAndThrowAsync(request);

            await _passwordResetService.ResetAsync(request);
            return NoContent();
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();
            var user = await _authenticationService.GetUserByIdAsync(userId);
            return Ok(user);
        }

        [Authorize]
        [HttpPut("me")]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var result = await _mediator.Send(
                new UpdateMyProfileCommand(userId, request.Name, request.Surname, request.Company));
            return Ok(result);
        }

        [Authorize]
        [HttpPut("me/avatar")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UploadMyAvatar(IFormFile photo)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var url = await _mediator.Send(new UpdateMyAvatarCommand(userId, photo));
            return Ok(new { avatarUrl = url });
        }

        [Authorize]
        [HttpDelete("me/avatar")]
        public async Task<IActionResult> RemoveMyAvatar()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            await _mediator.Send(new UpdateMyAvatarCommand(userId, null));
            return NoContent();
        }

        [Authorize]
        [HttpPut("me/password")]
        public async Task<IActionResult> ChangeMyPassword([FromBody] ChangePasswordRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            await _mediator.Send(
                new ChangeMyPasswordCommand(userId, request.CurrentPassword, request.NewPassword, request.ConfirmNewPassword));
            return NoContent();
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers(string? search, bool? blocked, int page = 1, int pageSize = 10)
        {
            var result = await _mediator.Send(new GetAllUsersQuery(search, page, pageSize, blocked));
            return Ok(result);
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserById(string id)
        {
            var result = await _mediator.Send(new GetUserByIdQuery(id));
            return Ok(result);
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPut("{id}/block")]
        public async Task<IActionResult> Block(string id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var result = await _mediator.Send(new SetUserBlockedCommand(id, true, currentUserId));
            return Ok(result);
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPut("{id}/unblock")]
        public async Task<IActionResult> Unblock(string id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var result = await _mediator.Send(new SetUserBlockedCommand(id, false, currentUserId));
            return Ok(result);
        }
    }
}