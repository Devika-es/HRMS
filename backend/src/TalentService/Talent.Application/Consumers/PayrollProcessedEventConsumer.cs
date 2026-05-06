using HRMS.Messaging.Events;
using MassTransit;
using System.Threading.Tasks;

namespace Talent.Application.Consumers;

/// <summary>
/// Listens for payroll processed events — can be used to trigger
/// increment letters or update appraisal records after disbursement.
/// </summary>
public class PayrollProcessedEventConsumer : IConsumer<PayrollProcessedEvent>
{
    public Task Consume(ConsumeContext<PayrollProcessedEvent> context)
    {
        // Hook point: trigger increment letter generation, update appraisal status, etc.
        return Task.CompletedTask;
    }
}
