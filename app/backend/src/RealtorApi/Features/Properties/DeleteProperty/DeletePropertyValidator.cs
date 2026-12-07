using FluentValidation;

namespace RealtorApi.Features.Properties.DeleteProperty;

public sealed class DeletePropertyValidator : AbstractValidator<DeletePropertyCommand>
{
    public DeletePropertyValidator()
    {
        RuleFor(command => command.Id)
            .NotNull()
            .WithMessage("El identificador debe tener formato UUID canonico.");
    }
}
