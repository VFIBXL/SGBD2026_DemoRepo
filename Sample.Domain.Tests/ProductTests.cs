using Sample.Domain;
using Sample.Domain.Exceptions;

namespace Sample.Domain.Tests
{
    /// <summary>
    /// Tests unitaires purs : aucune base, aucune dépendance. On vérifie les règles métier de Product.
    /// </summary>
    public class ProductTests
    {
        [Fact]
        public void Constructor_ValidValues_SetsProperties()
        {
            var product = new Product("Clavier", 49.99m);

            Assert.Equal("Clavier", product.Name);
            Assert.Equal(49.99m, product.Price);
            Assert.Equal(0, product.Id); // pas encore persisté
        }

        [Fact]
        public void Constructor_WithId_SetsId()
        {
            var product = new Product(7, "Souris", 19.90m);

            Assert.Equal(7, product.Id);
            Assert.Equal("Souris", product.Name);
            Assert.Equal(19.90m, product.Price);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\n")]
        public void Constructor_InvalidName_ThrowsProductNameRequiredException(string? name)
        {
            var ex = Assert.Throws<ProductNameRequiredException>(() => new Product(name!, 10m));

            Assert.Equal("Product name is required.", ex.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ConstructorWithId_InvalidName_ThrowsProductNameRequiredException(string? name)
        {
            // Le constructeur avec Id chaîne vers l'autre : la règle s'applique aussi
            Assert.Throws<ProductNameRequiredException>(() => new Product(1, name!, 10m));
        }

        [Fact]
        public void ProductNameRequiredException_IsADomainException()
        {
            // L'API traduit toute DomainException en HTTP 400 : ce lien de parenté est un contrat.
            Assert.IsAssignableFrom<DomainException>(new ProductNameRequiredException());
        }

        [Fact]
        public void ToString_ContainsIdAndName()
        {
            var text = new Product(3, "Écran", 199m).ToString();

            Assert.Contains("3", text);
            Assert.Contains("Écran", text);
        }
    }
}
