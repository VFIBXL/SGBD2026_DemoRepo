using Dapper;
using PubsCourse.Application.Authors;
using PubsCourse.Domain.Entities;
using PubsCourse.Infrastructure.Shared;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace PubsCourse.Infrastructure.Authors
{
    public sealed class DapperAuthorRepository : BaseRepo, IAuthorRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public DapperAuthorRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IReadOnlyList<Author>> GetAllAsync(CancellationToken ct = default)
        {
            // Nom de la ressource embarquée : "PubsCourse.Infrastructure.Authors.GetAllAuthors.sql"
            // → des POINTS (pas de '/') : on cherche donc "Authors.GetAllAuthors.sql".
            string sql = LoadFileFromAssembly("Authors.GetAllAuthors.sql");

            using (IDbConnection cn = _connectionFactory.Create())
            {
                CommandDefinition command = new CommandDefinition(
                    sql,
                    commandTimeout: _connectionFactory.CommandTimeoutSeconds, // vient de DatabaseOptions
                    cancellationToken: ct);

                IEnumerable<Author> rows = await cn.QueryAsync<Author>(command);
                return rows.ToList();
            }   // ← cn.Dispose() est appelé ICI : la connexion retourne dans le pool
        }
    }
}