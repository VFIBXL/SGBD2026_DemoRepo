using Pubs.Application.Authors;
using Pubs.Domain.Entities;

namespace Pubs.Tests;

/// <summary>Jeux de données partagés par toutes les couches de tests (valeurs reprises de pubs).</summary>
internal static class TestData
{
    public const string WhiteId = "172-32-1176";
    public const string GreenId = "213-46-8915";
    public const string UnknownId = "999-99-9999";

    public static Author White() =>
        Author.Create(WhiteId, "White", "Johnson", "408 496-7223", "10932 Bigge Rd.", "Menlo Park", "CA", "94025", true);

    public static Author Green() =>
        Author.Create(GreenId, "Green", "Marjorie", "415 986-7020", "309 63rd St. #411", "Oakland", "CA", "94618", true);

    public static Title BusyExecutive() =>
        Title.Create("BU1032", "The Busy Executive's Database Guide", "business", 19.99m, new DateTime(1991, 6, 12));

    public static Title ComputerStress() =>
        Title.Create("BU2075", "You Can Combat Computer Stress!", "business", 2.99m, new DateTime(1991, 6, 30));

    public static CreateAuthorRequest ValidRequest(string id = "111-22-3333") =>
        new(id, "Doe", "Jane", null, null, "Brussels", "BX", "12000", true);
}
