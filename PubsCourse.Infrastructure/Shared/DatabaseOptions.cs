using System.ComponentModel.DataAnnotations;

namespace PubsCourse.Infrastructure.Shared
{
    /// <summary>
    /// Paramètres de la base, lus dans la section "Database" de appsettings.json :
    ///
    ///   "Database": {
    ///     "ConnectionString": "Server=...;Database=pubs;...",
    ///     "CommandTimeoutSeconds": 30
    ///   }
    ///
    /// Les noms des propriétés doivent correspondre EXACTEMENT aux clés du JSON (binding par nom).
    /// Les attributs [Required]/[Range] sont vérifiés au démarrage (ValidateDataAnnotations + ValidateOnStart).
    /// </summary>
    public class DatabaseOptions
    {
        public const string SectionName = "Database";

        [Required(ErrorMessage = "Database:ConnectionString est obligatoire.")]
        public string ConnectionString { get; set; } = string.Empty;

        [Range(1, 600, ErrorMessage = "Database:CommandTimeoutSeconds doit être entre 1 et 600.")]
        public int CommandTimeoutSeconds { get; set; } = 30;
    }
}
