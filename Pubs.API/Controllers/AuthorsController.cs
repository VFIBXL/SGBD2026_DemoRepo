using Microsoft.AspNetCore.Mvc;
using Pubs.Application.Authors;

namespace Pubs.API.Controllers
{
    /// <summary>
    /// Contrôleur "maigre" : il traduit HTTP → use case → HTTP. Rien d'autre.
    /// Pas de SQL, pas de règle métier, pas de try/catch (voir GlobalExceptionHandler).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AuthorsController : ControllerBase
    {
        private readonly GetAllAuthorsUseCase _getAllAuthors;
        private readonly GetAuthorByIdUseCase _getAuthorById;
        private readonly CreateAuthorUseCase _createAuthor;
        private readonly DeleteAuthorUseCase _deleteAuthor;

        // Les use cases sont injectés par le conteneur DI (enregistrés dans AddApplication()).
        public AuthorsController(
            GetAllAuthorsUseCase getAllAuthors,
            GetAuthorByIdUseCase getAuthorById,
            CreateAuthorUseCase createAuthor,
            DeleteAuthorUseCase deleteAuthor)
        {
            _getAllAuthors = getAllAuthors;
            _getAuthorById = getAuthorById;
            _createAuthor = createAuthor;
            _deleteAuthor = deleteAuthor;
        }

        // GET api/authors
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<AuthorDto>>> GetAll(CancellationToken ct)
        {
            IReadOnlyList<AuthorDto> authors = await _getAllAuthors.ExecuteAsync(ct);
            return Ok(authors);
        }

        // GET api/authors/172-32-1176
        [HttpGet("{id}")]
        public async Task<ActionResult<AuthorDetailsDto>> GetById(string id, CancellationToken ct)
        {
            // Si l'auteur n'existe pas, le use case lance NotFoundException → 404 (GlobalExceptionHandler).
            AuthorDetailsDto author = await _getAuthorById.ExecuteAsync(id, ct);
            return Ok(author);
        }

        // POST api/authors
        [HttpPost]
        public async Task<ActionResult<AuthorDto>> Create(CreateAuthorRequest request, CancellationToken ct)
        {
            AuthorDto created = await _createAuthor.ExecuteAsync(request, ct);

            // 201 Created + en-tête Location: /api/Authors/{id}
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // DELETE api/authors/172-32-1176
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id, CancellationToken ct)
        {
            await _deleteAuthor.ExecuteAsync(id, ct);
            return NoContent();
        }
    }
}
