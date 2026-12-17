using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Starter_Kit.Application.Services;
using Starter_Kit.Domain.Entities;

namespace Starter_Kit.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CategoriesController(CategoryService categoryService) : ControllerBase
{
    /// <summary>Get paginated list of active categories.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null)
        => Ok(await categoryService.GetPagedAsync(pageNumber, pageSize, search));

    /// <summary>Get a single category by ID.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
        => Ok(await categoryService.GetByIdAsync(id));

    /// <summary>Create a new category.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Category category)
    {
        Category result = await categoryService.CreateAsync(category);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Update an existing category.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] Category category)
        => Ok(await categoryService.UpdateAsync(id, category));

    /// <summary>Soft-delete a category by ID.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await categoryService.DeleteAsync(id);
        return NoContent();
    }
}
