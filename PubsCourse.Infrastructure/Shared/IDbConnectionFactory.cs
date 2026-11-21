using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace PubsCourse.Infrastructure.Shared
{
    public interface IDbConnectionFactory
    {
        /// <summary>Crée une connexion (fermée) : Dapper l'ouvre et la referme lui-même.</summary>
        IDbConnection Create();

        /// <summary>Timeout à passer aux commandes Dapper (CommandDefinition.commandTimeout).</summary>
        int CommandTimeoutSeconds { get; }
    }

    /// <summary>
    /// Reçoit la configuration via IOptions&lt;DatabaseOptions&gt; :
    /// la chaîne de connexion vient de appsettings.json (ou des user secrets / variables d'environnement),
    /// jamais écrite en dur dans le code.
    /// </summary>
    public sealed class SqlConnectionFactory : IDbConnectionFactory
    {
        private readonly DatabaseOptions _options;

        public SqlConnectionFactory(IOptions<DatabaseOptions> options)
        {
            // .Value = l'objet DatabaseOptions rempli à partir de la section "Database"
            _options = options.Value;
        }

        public int CommandTimeoutSeconds
        {
            get { return _options.CommandTimeoutSeconds; }
        }

        public IDbConnection Create()
        {
            return new SqlConnection(_options.ConnectionString);
        }
    }
}
