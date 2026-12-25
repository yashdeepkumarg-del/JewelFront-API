using JewelFront.Application.DTOs;
using JewelFront.Application.Interfaces;
using JewelFront.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Api.Controllers;

[ApiController]
[Route("api/v1/catalog")]
[Authorize]
public class CatalogController : ControllerBase
{
    private readonly IJewelDbContext _db;

    public CatalogController(IJewelDbContext db)
    {
        _db = db;
    }

    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetCategories(CancellationToken ct)
    {
        var items = await _db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Code, c.Name))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("designs")]
    public async Task<ActionResult<IReadOnlyList<JewelDesignDto>>> GetDesigns([FromQuery] Guid? categoryId, CancellationToken ct)
    {
        var query = _db.JewelDesigns.Include(d => d.Category).Where(d => d.IsActive);
        if (categoryId.HasValue)
            query = query.Where(d => d.CategoryId == categoryId.Value);

        var items = await query
            .OrderBy(d => d.StyleCode)
            .Select(d => new JewelDesignDto(
                d.Id, d.CategoryId, d.Category.Name, d.StyleCode, d.Name,
                d.HsnCode, d.MetalType, d.DefaultPurity, d.ImageUrl))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("designs")]
    [Authorize(Roles = "AppAdmin,ShowroomAdmin")]
    public async Task<ActionResult<JewelDesignDto>> CreateDesign([FromBody] CreateJewelDesignRequest request, CancellationToken ct)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.IsActive, ct);
        if (category is null)
            return NotFound(new { message = "Category not found." });

        var styleCode = request.StyleCode.Trim().ToUpperInvariant();
        if (await _db.JewelDesigns.AnyAsync(d => d.StyleCode == styleCode, ct))
            return Conflict(new { message = $"Style code '{styleCode}' already exists." });

        var design = new JewelDesign
        {
            CategoryId = category.Id,
            StyleCode = styleCode,
            Name = request.Name.Trim(),
            HsnCode = string.IsNullOrWhiteSpace(request.HsnCode) ? "7113" : request.HsnCode.Trim(),
            MetalType = request.MetalType,
            DefaultPurity = request.DefaultPurity.Trim().ToUpperInvariant(),
            ImageUrl = request.ImageUrl
        };

        _db.JewelDesigns.Add(design);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetDesigns), new { categoryId = design.CategoryId },
            new JewelDesignDto(design.Id, category.Id, category.Name, design.StyleCode, design.Name,
                design.HsnCode, design.MetalType, design.DefaultPurity, design.ImageUrl));
    }
}
