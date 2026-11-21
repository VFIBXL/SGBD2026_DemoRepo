using System;
using System.Collections.Generic;
using System.Text;

namespace PubsCourse.Application.Authors
{
    public class GetAllAuthorsUseCase
    {
        private readonly IAuthorRepository _repository;

        public GetAllAuthorsUseCase(IAuthorRepository repository)
        {
            _repository = repository;
        }

        public async Task<IReadOnlyList<AuthorDto>> ExecuteAsync(CancellationToken ct = default)
        {
            var authors = await _repository.GetAllAsync(ct);
            return authors.Select(a => a.ToDto()).ToList();
        }
    }
}
