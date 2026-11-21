using Microsoft.AspNetCore.Http;
using Pubs.API.ExceptionHandling;
using Pubs.Application.Exceptions;
using Pubs.Domain.Exceptions;

namespace Pubs.Tests.API;

/// <summary>
/// Test unitaire de la politique d'erreurs : quelle exception donne quel code HTTP.
/// (Le comportement HTTP complet est vérifié dans AuthorsApiTests.)
/// </summary>
public class GlobalExceptionHandlerTests
{
    public static TheoryData<Exception, int> Cases => new()
    {
        { new DomainException("x"),                    StatusCodes.Status400BadRequest },
        { new InvalidLastNameException(""),            StatusCodes.Status400BadRequest }, // sous-classe → même règle
        { new NotFoundException("Author", "1"),        StatusCodes.Status404NotFound },
        { new ConflictException("x"),                  StatusCodes.Status409Conflict },
        { new DataStoreUnavailableException("x"),      StatusCodes.Status503ServiceUnavailable },
        { new InvalidOperationException("x"),          StatusCodes.Status500InternalServerError },
        { new NullReferenceException(),                StatusCodes.Status500InternalServerError },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Classify_maps_each_exception_to_its_status_code(Exception exception, int expectedStatus)
    {
        var (status, title) = GlobalExceptionHandler.Classify(exception);

        Assert.Equal(expectedStatus, status);
        Assert.False(string.IsNullOrWhiteSpace(title));
    }
}
