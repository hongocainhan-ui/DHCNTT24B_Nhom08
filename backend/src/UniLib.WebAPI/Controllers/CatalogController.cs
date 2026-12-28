using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Domain.Entities;

namespace UniLib.WebAPI.Controllers;

/// <summary>
/// Danh mục dùng chung cho ô lọc và form nhập sách (đề bài R3):
/// GET /categories, /authors, /publishers, /shelves.
/// </summary>
[Route("api/v1")]
public sealed class CatalogController(IApplicationDbContext db) : ApiControllerBase
{
    /// <summary>Danh sách thể loại sách.</summary>
    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetCategories(CancellationToken ct)
    {
        var items = await db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description))
            .ToListAsync(ct);
        return Ok(items);
    }

    /// <summary>Danh sách tác giả.</summary>
    [HttpGet("authors")]
    public async Task<ActionResult<IReadOnlyList<AuthorDto>>> GetAuthors(CancellationToken ct)
    {
        var items = await db.Authors.AsNoTracking()
            .OrderBy(a => a.Name)
            .Select(a => new AuthorDto(a.Id, a.Name, a.Description))
            .ToListAsync(ct);
        return Ok(items);
    }

    /// <summary>Danh sách nhà xuất bản.</summary>
    [HttpGet("publishers")]
    public async Task<ActionResult<IReadOnlyList<PublisherDto>>> GetPublishers(CancellationToken ct)
    {
        var items = await db.Publishers.AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new PublisherDto(p.Id, p.Name, p.Description))
            .ToListAsync(ct);
        return Ok(items);
    }

    /// <summary>Danh sách kệ sách (mã kệ, vd. A1, B2).</summary>
    [HttpGet("shelves")]
    public async Task<ActionResult<IReadOnlyList<ShelfDto>>> GetShelves(CancellationToken ct)
    {
        var items = await db.Shelves.AsNoTracking()
            .OrderBy(s => s.Code)
            .Select(s => new ShelfDto(s.Id, s.Code, s.Description))
            .ToListAsync(ct);
        return Ok(items);
    }

    public sealed record CategoryDto(Guid Id, string Name, string? Description);
    public sealed record AuthorDto(Guid Id, string Name, string? Description);
    public sealed record PublisherDto(Guid Id, string Name, string? Description);
    public sealed record ShelfDto(Guid Id, string Code, string? Description);
}
