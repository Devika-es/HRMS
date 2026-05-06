using HRMS.Messaging.Events;
using MassTransit;
using System.Threading.Tasks;

namespace Payroll.Application.Consumers;

/// <summary>
/// When an employee is Resigned or Terminated, Payroll must stop
/// including them in future payroll runs and flag their final settlement.
/// </summary>
public class EmployeeStatusChangedEventConsumer : IConsumer<EmployeeStatusChangedEvent>
{
    public Task Consume(ConsumeContext<EmployeeStatusChangedEvent> context)
    {
        var e = context.Message;
        // Hook point: if NewStatus is Resigned/Terminated, mark salary assignment
        // as inactive so they're excluded from the next payroll run.
        // Also trigger Full & Final (FnF) settlement calculation.
        return Task.CompletedTask;
    }
}
