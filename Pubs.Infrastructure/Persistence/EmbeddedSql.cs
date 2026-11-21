using System.Collections.Concurrent;
using System.Reflection;

namespace Pubs.Infrastructure.Persistence;

/// <summary>
/// Lit les fichiers .sql embarqués dans la DLL Pubs.Infrastructure (EmbeddedResource dans le .csproj).
///
///   EmbeddedSql.Load("Authors/GetAllAuthors.sql")
///     → ressource "Pubs.Infrastructure.SQL.Authors.GetAllAuthors.sql"
///
/// Le nom d'une ressource = namespace racine + chemin du fichier, avec des points à la place des '/'.
/// Chaque fichier n'est lu qu'UNE fois (cache) : les appels suivants ne coûtent rien.
/// </summary>
public static class EmbeddedSql
{
    private static readonly Assembly Assembly = typeof(EmbeddedSql).Assembly;
    private const string Prefix = "Pubs.Infrastructure.SQL.";
    private static readonly ConcurrentDictionary<string, string> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="relativePath">Chemin sous le dossier SQL, ex. "Authors/GetAllAuthors.sql".</param>
    public static string Load(string relativePath) => Cache.GetOrAdd(relativePath, Read);

    /// <summary>Toutes les ressources SQL embarquées (chemins relatifs) : utile pour les tests.</summary>
    public static IEnumerable<string> All() =>
        Assembly.GetManifestResourceNames()
                .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal))
                .Select(n => n[Prefix.Length..]);

    private static string Read(string relativePath)
    {
        // Nom EXACT (et pas EndsWith) : "GetAll.sql" ne doit pas trouver "Authors.GetAll.sql" ET "Titles.GetAll.sql".
        var resourceName = Prefix + relativePath.Replace('/', '.').Replace('\\', '.');

        using var stream = Assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException(
                $"Ressource SQL '{relativePath}' introuvable. Le fichier est-il en EmbeddedResource ? " +
                $"Disponibles : {string.Join(", ", All())}");

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
