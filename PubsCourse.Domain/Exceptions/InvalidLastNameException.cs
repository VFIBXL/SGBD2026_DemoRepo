using System;
using System.Collections.Generic;
using System.Text;

namespace PubsCourse.Domain.Exceptions
{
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
