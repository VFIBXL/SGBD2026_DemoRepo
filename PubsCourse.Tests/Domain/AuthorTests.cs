using PubsCourse.Domain.Entities;
using PubsCourse.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace PubsCourse.Tests.Domain
{
    public class AuthorTests
    {
        private static Author CreateWith(
       string id = "111-22-3333", string lastName = "Doe", string firstName = "Jane",
       string? phone = "02 123 45 67", string? state = "BX", string? zip = "12000") =>
       Author.Create(id, lastName, firstName, phone, "Rue de la Loi 1", "Brussels", state, zip, true);

        [Fact]
        public void Create_with_valid_data_sets_all_properties()
        {
            var author = Author.Create("111-22-3333", "  Doe ", " Jane", "02 123 45 67", "Rue de la Loi 1", "Brussels", "bx", "12000", true);

            Assert.Equal("111-22-3333", author.Id);
            Assert.Equal("Doe", author.LastName);      // espaces supprimés
            Assert.Equal("Jane", author.FirstName);
            Assert.Equal("02 123 45 67", author.Phone);
            Assert.Equal("Rue de la Loi 1", author.Address);
            Assert.Equal("Brussels", author.City);
            Assert.Equal("BX", author.State);          // mis en majuscules
            Assert.Equal("12000", author.Zip);
            Assert.True(author.Contract);
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void Create_without_last_name_throws(string lastName)
        {
            Assert.Throws<InvalidLastNameException>(() => CreateWith(lastName: lastName));
        }

        [Fact]
        public void Create_with_last_name_longer_than_40_throws()
        {
            Assert.Throws<InvalidLastNameException>(() => CreateWith(lastName: new string('x', 41)));
        }

        [Fact]
        public void Create_with_last_name_of_exactly_40_is_accepted()
        {
            Assert.Equal(40, CreateWith(lastName: new string('x', 40)).LastName.Length);
        }
    }
}
