using FluentValidation;

namespace MedSync.Application.Commands.Auth.RegisterClinic;

public class RegisterClinicCommandValidator : AbstractValidator<RegisterClinicCommand>
{
    public RegisterClinicCommandValidator()
    {
        RuleFor(x => x.ClinicName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ClinicEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.ClinicPhone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.AdminFirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.AdminLastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.AdminEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.AdminPassword).NotEmpty().MinimumLength(8);
    }
}
