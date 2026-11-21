using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PubsCourse.Application.Authors;

namespace PubsCourse.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthorsController : ControllerBase
    {
        public readonly GetAllAuthorsUseCase _getAllAuthors;

        public AuthorsController(GetAllAuthorsUseCase getAllAuthors)
        {
            _getAllAuthors = getAllAuthors;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<AuthorDto>>> GetAll(CancellationToken ct)
        {
            IReadOnlyList<AuthorDto> authors = await _getAllAuthors.ExecuteAsync(ct);
            return Ok(authors);
        }
    }
}
