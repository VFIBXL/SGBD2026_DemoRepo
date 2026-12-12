using System.Net;

namespace WinPubsCourseApiClient.Services
{
    /// <summary>
    /// L'API a répondu, mais avec un code d'erreur (4xx / 5xx).
    /// Le message vient du ProblemDetails renvoyé par l'API quand il existe.
    /// </summary>
    public class ApiException : Exception
    {
        public HttpStatusCode StatusCode { get; }

        public ApiException(HttpStatusCode statusCode, string message)
            : base(message)
        {
            StatusCode = statusCode;
        }
    }

    /// <summary>Format ProblemDetails (RFC 9457) renvoyé par l'API en cas d'erreur.</summary>
    internal class ProblemDetailsDto
    {
        public int? Status { get; set; }
        public string? Title { get; set; }
        public string? Detail { get; set; }
    }
}
