namespace WinPubsCourseApiClient.Models
{
    /// <summary>
    /// Copie CÔTÉ CLIENT du JSON renvoyé par GET api/authors.
    ///
    /// Le client ne référence PAS PubsCourse.Application : il ne dépend que du "contrat" HTTP (le JSON).
    /// Le serveur peut changer son code interne sans casser le client, tant que le JSON reste le même.
    ///
    /// Le JSON est en camelCase ("fullName") ; GetFromJsonAsync ignore la casse → FullName est bien rempli.
    /// Des propriétés publiques { get; set; } : c'est ce que le DataGridView affiche en colonnes.
    /// </summary>
    public class AuthorDto
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? Zip { get; set; }
        public bool Contract { get; set; }
    }
}
