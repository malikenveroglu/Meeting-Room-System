using FluentValidation;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.HardDeleteRoom
{
    public class HardDeleteRoomCommandValidator : AbstractValidator<HardDeleteRoomCommand>
    {
        public HardDeleteRoomCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);
        }
    }
}