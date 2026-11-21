using Pubs.Application.Authors;

namespace Pubs.Tests.Application;

/// <summary>Le mapping Entité → DTO : ce que l'API exposera réellement.</summary>
public class AuthorMappingTests
{
    [Fact]
    public void ToDto_copies_fields_and_builds_full_name()
    {
        var dto = TestData.White().ToDto();

        Assert.Equal(new AuthorDto(TestData.WhiteId, "Johnson White", "408 496-7223",
                                   "10932 Bigge Rd.", "Menlo Park", "CA", "94025", true), dto);
    }

    [Fact]
    public void ToDetailsDto_includes_titles()
    {
        var green = TestData.Green();
        green.AddTitle(TestData.BusyExecutive());

        var dto = green.ToDetailsDto();

        var title = Assert.Single(dto.Titles);
        Assert.Equal(new TitleDto("BU1032", "The Busy Executive's Database Guide", "business", 19.99m, new DateOnly(1991, 6, 12)), title);
    }

    [Fact]
    public void TitleDto_keeps_only_the_date_part()
    {
        var title = Pubs.Domain.Entities.Title.Create("XX0001", "T", "business", null, new DateTime(2020, 1, 2, 15, 30, 0));

        Assert.Equal(new DateOnly(2020, 1, 2), title.ToDto().PublishedOn);
        Assert.Null(title.ToDto().Price);
    }
}
