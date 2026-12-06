using System.Net;

namespace DigitalAi.Agility.Mcp.Core.Models;

/// <summary>
/// Represents an HTTP or configuration error while communicating with Digital.ai Agility.
/// </summary>
public sealed class AgilityApiException : Exception
{
    public HttpStatusCode? StatusCode { get; }
    public string Endpoint { get; }
    public string? ResponseBody { get; }

    public AgilityApiException(string message, string endpoint, HttpStatusCode? statusCode = null, string? responseBody = null, Exception? innerException = null)
        : base(message, innerException)
    {
        Endpoint = endpoint;
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }
}
