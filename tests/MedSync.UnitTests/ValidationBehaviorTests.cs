using FluentAssertions;
using FluentValidation;
using MediatR;
using MedSync.Application.Behaviors;
using MedSync.Application.Commands.Appointments.BookAppointment;
using MedSync.Contracts.Appointments;
using Xunit;

namespace MedSync.UnitTests;

public class ValidationBehaviorTests
{
    private static ValidationBehavior<BookAppointmentCommand, AppointmentResponse> Behavior() =>
        new([new BookAppointmentCommandValidator()]);

    private static readonly AppointmentResponse Dummy =
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Confirmed", DateTimeOffset.UtcNow, null);

    [Fact]
    public async Task Invalid_command_throws_and_never_reaches_the_handler()
    {
        var handlerCalled = false;
        RequestHandlerDelegate<AppointmentResponse> next = () => { handlerCalled = true; return Task.FromResult(Dummy); };

        var act = () => Behavior().Handle(new BookAppointmentCommand(Guid.Empty, Guid.Empty, Guid.Empty), next, default);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo("PatientId", "DoctorId", "SlotId");
        handlerCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Valid_command_passes_through_to_the_handler()
    {
        RequestHandlerDelegate<AppointmentResponse> next = () => Task.FromResult(Dummy);

        var result = await Behavior().Handle(
            new BookAppointmentCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), next, default);

        result.Should().BeSameAs(Dummy);
    }

    [Fact]
    public async Task Request_without_validators_passes_through()
    {
        var behavior = new ValidationBehavior<BookAppointmentCommand, AppointmentResponse>([]);
        RequestHandlerDelegate<AppointmentResponse> next = () => Task.FromResult(Dummy);

        var result = await behavior.Handle(new BookAppointmentCommand(Guid.Empty, Guid.Empty, Guid.Empty), next, default);

        result.Should().BeSameAs(Dummy);
    }
}
