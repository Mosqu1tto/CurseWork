using EgfssQueue.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EgfssQueue.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _context.Categories
            .Include(c => c.Services)
            .Select(c => new 
            { 
                c.Id, 
                c.Name, 
                c.Description,
                Services = c.Services.Select(s => new { s.Id, s.Name, s.RequiredDocuments })
            })
            .ToListAsync();
            
        return Ok(categories);
    }
}
