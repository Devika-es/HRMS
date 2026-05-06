using HRMS.Messaging.Events;
using MassTransit;
using System.Threading.Tasks;

namespace Payroll.Application.Consumers;

/// <summary>
/// Receives daily attendance records from Workforce.
/// Used during payroll computation to calculate LOP (Loss of Pay)
/// for absent/late days based on salary structure.
/// </summary>
public class AttendanceMarkedEventConsumer : IConsumer<AttendanceMarkedEvent>
{
    public Task Consume(ConsumeContext<AttendanceMarkedEvent> context)
    {
        // Hook point: store attendance summary per employee per month.
        // During payroll run, query this to compute LOP deductions.
        return Task.CompletedTask;
    }
}
