using Pubs.Domain.Entities;
using Pubs.Domain.Exceptions;

namespace Pubs.Tests.Domain;

/// <summary>
/// Tests unitaires PURS de l'entité Author : aucune base, aucun mock.
/// On vérifie que les règles métier (reprises des contraintes CHECK de pubs) sont respectées.
/// </summary>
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
        Assert.Empty(author.Titles);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_without_phone_uses_UNKNOWN_like_the_pubs_default(string? phone)
    {
        Assert.Equal("UNKNOWN", CreateWith(phone: phone).Phone);
    }

    [Fact]
    public void Create_accepts_null_optional_fields()
    {
        var author = Author.Create("111-22-3333", "Doe", "Jane", null, null, null, null, null, false);

        Assert.Null(author.Address);
        Assert.Null(author.City);
        Assert.Null(author.State);
        Assert.Null(author.Zip);
        Assert.False(author.Contract);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("172321176")]     // sans tirets
    [InlineData("172-32-117")]    // trop court
    [InlineData("172-32-11766")]  // trop long
    [InlineData("A72-32-1176")]   // lettre
    public void Create_with_invalid_id_throws(string id)
    {
        var ex = Assert.Throws<DomainException>(() => CreateWith(id: id));
        Assert.Contains("au_id", ex.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_without_last_name_throws_InvalidLastNameException(string? lastName)
    {
        var ex = Assert.Throws<InvalidLastNameException>(() => CreateWith(lastName: lastName!));

        Assert.Equal(lastName, ex.LastName);
        Assert.Equal("Le nom de l'auteur est obligatoire.", ex.Message);
    }

    [Fact]
    public void Create_with_last_name_longer_than_40_throws_InvalidLastNameException()
    {
        var tooLong = new string('x', 41);

        var ex = Assert.Throws<InvalidLastNameException>(() => CreateWith(lastName: tooLong));

        Assert.Equal(tooLong, ex.LastName);
        Assert.Equal("Le nom de l'auteur fait 41 caractères (maximum 40).", ex.Message);
    }

    [Fact]
    public void InvalidLastNameException_is_a_DomainException()
    {
        // C'est ce qui permet au GlobalExceptionHandler de la traduire en 400 sans modification.
        var ex = Assert.ThrowsAny<DomainException>(() => CreateWith(lastName: ""));

        Assert.IsType<InvalidLastNameException>(ex);
    }

    [Fact]
    public void Other_rules_still_throw_a_plain_DomainException()
    {
        var ex = Assert.Throws<DomainException>(() => CreateWith(id: "abc")); // Throws = type EXACT

        Assert.IsNotType<InvalidLastNameException>(ex);
    }

    [Fact]
    public void Create_with_last_name_of_exactly_40_is_accepted()
    {
        Assert.Equal(40, CreateWith(lastName: new string('x', 40)).LastName.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_without_first_name_throws(string firstName)
    {
        Assert.Throws<DomainException>(() => CreateWith(firstName: firstName));
    }

    [Fact]
    public void Create_with_first_name_longer_than_20_throws()
    {
        Assert.Throws<DomainException>(() => CreateWith(firstName: new string('x', 21)));
    }

    [Fact]
    public void Create_with_phone_longer_than_12_throws()
    {
        Assert.Throws<DomainException>(() => CreateWith(phone: "0032 2 123 45 67"));
    }

    [Theory]
    [InlineData("C")]
    [InlineData("CAL")]
    public void Create_with_state_not_2_chars_throws(string state)
    {
        Assert.Throws<DomainException>(() => CreateWith(state: state));
    }

    [Theory]
    [InlineData("1234")]
    [InlineData("123456")]
    [InlineData("12a45")]
    public void Create_with_invalid_zip_throws(string zip)
    {
        Assert.Throws<DomainException>(() => CreateWith(zip: zip));
    }

    [Fact]
    public void AddTitle_adds_the_title()
    {
        var author = TestData.White();

        author.AddTitle(TestData.BusyExecutive());
        author.AddTitle(TestData.ComputerStress());

        Assert.Equal(["BU1032", "BU2075"], author.Titles.Select(t => t.Id));
    }

    [Fact]
    public void AddTitle_ignores_a_title_already_present()
    {
        var author = TestData.White();

        author.AddTitle(TestData.BusyExecutive());
        author.AddTitle(TestData.BusyExecutive()); // autre instance, même title_id

        Assert.Single(author.Titles);
    }

    [Fact]
    public void AddTitle_with_null_throws()
    {
        Assert.Throws<ArgumentNullException>(() => TestData.White().AddTitle(null!));
    }
}
