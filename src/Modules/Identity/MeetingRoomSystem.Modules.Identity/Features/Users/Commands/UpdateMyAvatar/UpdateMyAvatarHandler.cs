using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using MeetingRoomSystem.Modules.Identity.Entities;
using MeetingRoomSystem.Modules.Identity.Services.Implementations;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Identity.Features.Users.Commands.UpdateMyAvatar
{
    public class UpdateMyAvatarHandler : IRequestHandler<UpdateMyAvatarCommand, string?>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public UpdateMyAvatarHandler(UserManager<AppUser> userManager, IWebHostEnvironment env)
        {
            _userManager = userManager;
            _env = env;
        }

        public async Task<string?> Handle(UpdateMyAvatarCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null || user.IsDeleted)
                throw new NotFoundException("İstifadəçi tapılmadı.");

            var oldUrl = user.AvatarUrl;
            string? newUrl = null;

            if (request.Photo != null)
                newUrl = await AvatarStorage.SaveAsync(request.Photo, _env, cancellationToken);

            user.AvatarUrl = newUrl;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                AvatarStorage.DeleteIfExists(newUrl, _env);
                throw new ConflictException(string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            AvatarStorage.DeleteIfExists(oldUrl, _env);
            return newUrl;
        }
    }
}
