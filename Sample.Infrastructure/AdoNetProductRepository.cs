using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Sample.Application;
using Sample.Application.Exceptions;
using Sample.Domain;
using Sample.Domain.Exceptions;
using System.Data;

namespace Sample.Infrastructure
{
    public class AdoNetProductRepository : BaseRepo, IProductRepository
    {
        private readonly DatabaseOptions _options;

        public AdoNetProductRepository(IOptions<DatabaseOptions> options)
        {
            _options = options.Value;

            if (string.IsNullOrEmpty(_options.ConnectionString))
            {
                throw new ArgumentException("Connection string cannot be null or empty.", nameof(_options.ConnectionString));
            }
        }

        public Task<int> AddProductAsync(Product product, CancellationToken ct = default) =>
            ExecuteAsync(async connection =>
            {
                await using var command = CreateCommand(connection, LoadFileFromAssembly("AddProduct.sql"));
                command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = product.Name;
                command.Parameters.Add("@Price", SqlDbType.Decimal).Value = product.Price;

                var result = await command.ExecuteScalarAsync(ct);

                // ExecuteScalar renvoie null (aucune ligne) ou DBNull (valeur NULL) : on ne caste pas à l'aveugle.
                return result is int newProductId
                    ? newProductId
                    : throw new PersistenceException("L'insertion n'a retourné aucun identifiant.");
            }, ct);

        public Task<bool> DeleteProductAsync(int productId, CancellationToken ct = default) =>
            ExecuteAsync(async connection =>
            {
                await using var command = CreateCommand(connection, "Product_Delete", CommandType.StoredProcedure);
                command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

                return await command.ExecuteNonQueryAsync(ct) > 0;
            }, ct);

        public Task<IEnumerable<Product>> GetAllProductsAsync(CancellationToken ct = default) =>
            ExecuteAsync<IEnumerable<Product>>(async connection =>
            {
                await using var command = CreateCommand(connection, LoadFileFromAssembly("GetAllProducts.sql"));
                await using var reader = await command.ExecuteReaderAsync(ct);

                var products = new List<Product>();
                while (await reader.ReadAsync(ct))
                {
                    products.Add(MapProduct(reader));
                }
                return products;
            }, ct);

        public Task<Product?> GetProductByIdAsync(int productId, CancellationToken ct = default) =>
            ExecuteAsync(async connection =>
            {
                await using var command = CreateCommand(connection, LoadFileFromAssembly("GetProductById.sql"));
                command.Parameters.Add("@Id", SqlDbType.Int).Value = productId;

                await using var reader = await command.ExecuteReaderAsync(ct);
                return await reader.ReadAsync(ct) ? MapProduct(reader) : null;
            }, ct);

        public Task<bool> UpdateProductAsync(Product product, CancellationToken ct = default) =>
            ExecuteAsync(async connection =>
            {
                await using var command = CreateCommand(connection, "UPDATE Products SET Name = @Name, Price = @Price WHERE Id = @Id");
                command.Parameters.Add("@Id", SqlDbType.Int).Value = product.Id;
                command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = product.Name;
                command.Parameters.Add("@Price", SqlDbType.Decimal).Value = product.Price;

                return await command.ExecuteNonQueryAsync(ct) > 0;
            }, ct);

        /// <summary>
        /// Point unique d'accès à la base :
        /// - une connexion par appel, toujours fermée (await using), même en cas d'exception ;
        /// - les SqlException sont traduites en exceptions de l'Application ;
        /// - une annulation par le client reste une OperationCanceledException.
        /// </summary>
        private async Task<T> ExecuteAsync<T>(Func<SqlConnection, Task<T>> work, CancellationToken ct)
        {
            try
            {
                await using var connection = new SqlConnection(_options.ConnectionString);
                await connection.OpenAsync(ct);
                return await work(connection);
            }
            catch (SqlException) when (ct.IsCancellationRequested)
            {
                // SqlClient signale souvent l'annulation par une SqlException ("Operation cancelled by user").
                throw new OperationCanceledException(ct);
            }
            catch (SqlException ex)
            {
                throw SqlExceptionTranslator.Translate(ex);
            }
        }

        private SqlCommand CreateCommand(SqlConnection connection, string sql, CommandType commandType = CommandType.Text) =>
            new(sql, connection)
            {
                CommandType = commandType,
                CommandTimeout = _options.CommandTimeout
            };

        /// <summary>
        /// Transforme une ligne en Product. Une ligne invalide en base (NULL, nom vide...) est une erreur
        /// serveur (donnée corrompue), pas une erreur du client : on ne laisse pas sortir une DomainException (→ 400).
        /// </summary>
        private static Product MapProduct(SqlDataReader reader)
        {
            int id = reader.GetInt32("Id");
            try
            {
                if (reader.IsDBNull("Name") || reader.IsDBNull("Price"))
                {
                    throw new PersistenceException($"Le produit {id} contient des valeurs NULL inattendues.");
                }

                return new Product(id, reader.GetString("Name"), reader.GetDecimal("Price"));
            }
            catch (DomainException ex)
            {
                throw new PersistenceException($"Le produit {id} stocké en base est invalide.", ex);
            }
        }
    }
}
