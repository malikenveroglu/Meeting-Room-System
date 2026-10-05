using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using MeetingRoomSystem.Modules.Identity.DTOs;
using MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetAllUsers;
using MeetingRoomSystem.Modules.Identity.Options;
using MeetingRoomSystem.Modules.Identity.Services.Interfaces;

namespace MeetingRoomSystem.Modules.Identity.Controllers
{
    [Route("api/accounts")]
    [ApiController]
    public class AccountsController : ControllerBase
    {
        private readonly IAuthenticationService _authenticationService;
        private readonly IValidator<RegisterDto> _registerValidator;
        private readonly IValidator<LoginDto> _loginValidator;
        private readonly IMediator _mediator;

        public AccountsController(
            IAuthenticationService authenticationService,
            IValidator<RegisterDto> registerValidator,
            IValidator<LoginDto> loginValidator,
            IMediator mediator)
        {
            _authenticationService = authenticationService;
            _registerValidator = registerValidator;
            _loginValidator = loginValidator;
            _mediator = mediator;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto request)
        {
            await _registerValidator.ValidateAndThrowAsync(request);

            var response = await _authenticationService.RegisterAsync(request);
            return Created(string.Empty, response);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto request)
        {
            await _loginValidator.ValidateAndThrowAsync(request);

            var response = await _authenticationService.LoginAsync(request);
            return Ok(response);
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

        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers(string? search, int page = 1, int pageSize = 10)
        {
            var result = await _mediator.Send(new GetAllUsersQuery(search, page, pageSize));
            return Ok(result);
        }
    }
}