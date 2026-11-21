namespace Pubs.Domain.Entities;

/// <summary>
/// Entité métier correspondant à la table pubs.dbo.titles (un livre).
/// La propriété s'appelle Name (et pas Title) : en C#, un membre ne peut pas porter le nom de sa classe.
/// </summary>
public class Title
{
    public string Id { get; private set; } = default!;   // title_id varchar(6)
    public string Name { get; private set; } = default!; // title    varchar(80)
    public string Type { get; private set; } = default!; // type     char(12)
    public decimal? Price { get; private set; }          // price    money NULL
    public DateTime PublishedOn { get; private set; }    // pubdate  datetime

    private Title() { } // utilisé par Dapper

    public static Title Create(string id, string name, string type, decimal? price, DateTime publishedOn) =>
        new() { Id = id, Name = name, Type = type, Price = price, PublishedOn = publishedOn };
}
