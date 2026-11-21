namespace Pubs.Domain.Exceptions
{
    /// <summary>
    /// Le nom de l'auteur (au_lname varchar(40) NOT NULL) est invalide : vide ou trop long.
    ///
    /// Elle HÉRITE de DomainException : le GlobalExceptionHandler la traduit donc
    /// automatiquement en 400, sans rien modifier dans l'API (polymorphisme).
    /// Mais le code (et les tests) peuvent l'attraper précisément, et elle transporte
    /// la valeur fautive.
    /// </summary>
    public class InvalidLastNameException : DomainException
    {
        public const int MaxLength = 40;

        /// <summary>La valeur refusée (null si aucun nom n'a été fourni).</summary>
        public string? LastName { get; }

        public InvalidLastNameException(string? lastName)
            : base(BuildMessage(lastName))
        {
            LastName = lastName;
        }

        private static string BuildMessage(string? lastName)
        {
            if (string.IsNullOrWhiteSpace(lastName))
            {
                return "Le nom de l'auteur est obligatoire.";
            }

            return $"Le nom de l'auteur fait {lastName.Length} caractères (maximum {MaxLength}).";
        }
    }
}
