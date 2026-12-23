using KundliSoftware.Data;
using KundliSoftware.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KundliSoftware.Controllers;

[ApiController, Route("api/products")]
public sealed class ProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<ProductResponse>> List(CancellationToken ct) =>
        await db.Products.AsNoTracking()
            .Where(product => product.IsActive)
            .OrderBy(product => product.PricePaise)
            .Select(product => new ProductResponse(product.Id, product.Name, product.Description, product.PricePaise, product.IsActive))
            .ToListAsync(ct);
}
