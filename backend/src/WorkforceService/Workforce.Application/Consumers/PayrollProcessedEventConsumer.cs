using HRMS.Messaging.Events;
using MassTransit;
using System.Threading.Tasks;

namespace Workforce.Application.Consumers;

/// <summary>
/// When payroll is processed for a period, Workforce can use this
/// to reset monthly leave accruals or lock attendance records for that period.
/// </summary>
public class PayrollProcessedEventConsumer : IConsumer<PayrollProcessedEvent>
{
    public Task Consume(ConsumeContext<PayrollProcessedEvent> context)
    {
        // Hook point: lock attendance records for the processed period,
        // accrue earned leave for the month, reset monthly counters.
        return Task.CompletedTask;
    }
}
