using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegister.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(EquipmentService equipmentService) : ControllerBase
{
    /// <summary>Lists all categories in Czech alphabetical order.</summary>
    [HttpGet(Name = "ListCategories")]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> ListCategories(CancellationToken cancellationToken)
    {
        return Ok(await equipmentService.ListCategoriesAsync(cancellationToken));
    }
}
