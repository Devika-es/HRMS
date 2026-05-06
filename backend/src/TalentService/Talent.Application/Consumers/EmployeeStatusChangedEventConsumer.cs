using HRMS.Messaging.Events;
using MassTransit;
using System.Threading.Tasks;

namespace Talent.Application.Consumers;

/// <summary>
/// When an employee is Resigned or Terminated, Talent automatically
/// initiates the offboarding workflow for that employee.
/// </summary>
public class EmployeeStatusChangedEventConsumer : IConsumer<EmployeeStatusChangedEvent>
{
    public Task Consume(ConsumeContext<EmployeeStatusChangedEvent> context)
    {
        var e = context.Message;
        // Hook point: if NewStatus is Resigned/Terminated, create an OffboardingRecord
        // and trigger exit interview scheduling.
        return Task.CompletedTask;
    }
}
