namespace Talent.Application.Common;

/// <summary>Shared readable response for action endpoints (approve, update, submit etc.)</summary>
public record ActionResponse(bool Success, string Message);
