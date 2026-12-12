using System.Net.Http.Json;
using WinPubsCourseApiClient.Models;

namespace WinPubsCourseApiClient.Services
{
    /// <summary>
    /// Toute la communication HTTP avec PubsCourse.API est ici.
    /// Le formulaire ne voit ni URL, ni HttpClient, ni JSON : il appelle GetAllAsync().
    /// </summary>
    public class AuthorsApiClient
    {
        private readonly HttpClient _httpClient;

        public AuthorsApiClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        /// <summary>GET api/authors → la liste des auteurs.</summary>
        public async Task<List<AuthorDto>> GetAllAsync(CancellationToken ct = default)
        {
            using (HttpResponseMessage response = await _httpClient.GetAsync("api/authors", ct))
            {
                await EnsureSuccessAsync(response, ct);

                List<AuthorDto>? authors = await response.Content.ReadFromJsonAsync<List<AuthorDto>>(ct);
                return authors ?? new List<AuthorDto>();
            }
        }

        /// <summary>
        /// Si l'API renvoie une erreur, on lit son ProblemDetails pour afficher un message utile
        /// (ex. "Service indisponible") plutôt qu'un simple "500".
        /// </summary>
        private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            string message = $"Erreur HTTP {(int)response.StatusCode} ({response.ReasonPhrase})";

            if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
            {
                ProblemDetailsDto? problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>(ct);
                if (problem is not null)
                {
                    message = problem.Detail ?? problem.Title ?? message;
                }
            }

            throw new ApiException(response.StatusCode, message);
        }
    }
}
