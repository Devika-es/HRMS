using System;

namespace Workforce.Application.Common;

public static class IndianTime
{
    private static readonly TimeSpan IstOffset = TimeSpan.FromHours(5.5);

    public static DateTime Now => DateTimeOffset.UtcNow.ToOffset(IstOffset).DateTime;

    public static DateTime Today => Now.Date;
}
