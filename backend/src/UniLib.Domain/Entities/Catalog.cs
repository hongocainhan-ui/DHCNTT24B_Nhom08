using UniLib.Domain.Common;

namespace UniLib.Domain.Entities;

public class Category : BaseEntity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public ICollection<Book> Books { get; set; } = new List<Book>();
}

public class Publisher : BaseEntity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public ICollection<Book> Books { get; set; } = new List<Book>();
}

public class Author : BaseEntity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public ICollection<Book> Books { get; set; } = new List<Book>();
}

/// <summary>Kệ sách, vd. A1, B2.</summary>
public class Shelf : BaseEntity
{
    public string Code { get; set; } = null!;
    public string? Description { get; set; }
    public ICollection<BookCopy> Copies { get; set; } = new List<BookCopy>();
}
