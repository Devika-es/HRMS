using HRMS.Messaging.Events;
using MassTransit;
using System.Threading.Tasks;

namespace Employee.Application.Consumers;

/// <summary>
/// When Identity registers a new user, Employee service is notified.
/// Hook point: link the user account to an existing employee profile by email,
/// or flag the profile as "account created" for onboarding tracking.
/// </summary>
public class UserRegisteredEventConsumer : IConsumer<UserRegisteredEvent>
{
    public Task Consume(ConsumeContext<UserRegisteredEvent> context)
    {
        // Hook point: match by email to EmployeeProfile and store the UserId reference
        return Task.CompletedTask;
    }
}
