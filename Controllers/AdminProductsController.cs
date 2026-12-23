using KundliSoftware.Data;
using KundliSoftware.DTOs;
using KundliSoftware.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KundliSoftware.Controllers;
[ApiController, Authorize(Roles = "Admin"), Route("api/admin/products")]
public sealed class AdminProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<ProductResponse>> List(CancellationToken ct) => await db.Products.AsNoTracking().OrderBy(x => x.Id).Select(x => new ProductResponse(x.Id, x.Name, x.Description, x.PricePaise, x.IsActive)).ToListAsync(ct);

    [HttpPost]
    public async Task<ActionResult<ProductResponse>> Create(ProductRequest request, CancellationToken ct)
    {
        if (request.PricePaise <= 0 || string.IsNullOrWhiteSpace(request.Name)) return BadRequest("Name and a positive price are required.");
        var product = new Product { Name = request.Name.Trim(), Description = request.Description?.Trim(), PricePaise = request.PricePaise, IsActive = request.IsActive };
        db.Products.Add(product); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(List), new { id = product.Id }, new ProductResponse(product.Id, product.Name, product.Description, product.PricePaise, product.IsActive));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductRequest request, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct); if (product is null) return NotFound();
        if (request.PricePaise <= 0 || string.IsNullOrWhiteSpace(request.Name)) return BadRequest("Name and a positive price are required.");
        product.Name = request.Name.Trim(); product.Description = request.Description?.Trim(); product.PricePaise = request.PricePaise; product.IsActive = request.IsActive; product.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct); if (product is null) return NotFound();
        if (await db.Orders.AnyAsync(x => x.ProductId == id, ct)) return Conflict("Products used by orders cannot be deleted; deactivate them instead.");
        db.Products.Remove(product); await db.SaveChangesAsync(ct); return NoContent();
    }
}