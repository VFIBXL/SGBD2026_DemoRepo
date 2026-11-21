using PubsCourse.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace PubsCourse.Application.Authors
{
    public interface IAuthorRepository
    {
        Task<IReadOnlyList<Author>> GetAllAsync(CancellationToken ct = default);
    }
}
