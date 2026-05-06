namespace Workforce.Domain.Entities;

/// <summary>
/// Defines the default annual allocation for each leave type.
/// Used when initializing leave balances for new employees.
/// </summary>
public static class LeavePolicy
{
    public const string Sick = "Sick";
    public const string Casual = "Casual";
    public const string Earned = "Earned";
    public const string Unpaid = "Unpaid";

    /// <summary>
    /// Default annual leave allocations per leave type.
    /// Unpaid has no cap — set to a high number (999) to allow it freely.
    /// </summary>
    public static readonly Dictionary<string, int> DefaultAllocations = new()
    {
        { Sick,    10 },
        { Casual,  12 },
        { Earned,  15 },
        { Unpaid,  999 }
    };

    public static readonly string[] All = [Sick, Casual, Earned, Unpaid];
}
