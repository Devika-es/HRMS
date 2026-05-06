using System;
using System.Net;

namespace HRMS.Shared.Exceptions;

public class CustomException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public CustomException(string message, HttpStatusCode statusCode = HttpStatusCode.BadRequest) 
        : base(message)
    {
        StatusCode = statusCode;
    }
}

public class NotFoundException : CustomException
{
    public NotFoundException(string message) : base(message, HttpStatusCode.NotFound) { }
}

public class UnauthorizedException : CustomException
{
    public UnauthorizedException(string message) : base(message, HttpStatusCode.Unauthorized) { }
}
