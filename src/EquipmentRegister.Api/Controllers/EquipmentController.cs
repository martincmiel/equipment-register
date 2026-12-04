using System.ComponentModel.DataAnnotations;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;
using EquipmentRegister.Application.Repositories;
using EquipmentRegister.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegister.Api.Controllers;

[ApiController]
[Route("api/equipment")]
public sealed class EquipmentController(EquipmentService equipmentService) : ControllerBase
{
    /// <summary>Lists equipment one page of 10 at a time, with search, filters and sorting.</summary>
    /// <param name="search">Part of the inventory number or the name; case and diacritics are ignored.</param>
    /// <param name="categoryId">Only equipment in this category.</param>
    /// <param name="status">Only equipment in this status.</param>
    /// <param name="includeCancelled">Also list cancelled equipment.</param>
    /// <param name="sortBy">Column to sort by.</param>
    /// <param name="sortDirection">Sort direction.</param>
    /// <param name="page">Page number, starting at 1. A page past the last one comes back empty.</param>
    [HttpGet(Name = "ListEquipment")]
    [ProducesResponseType<PagedResult<EquipmentListItemResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<EquipmentListItemResponse>>> ListEquipment(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] EquipmentStatus? status,
        [FromQuery] bool includeCancelled = false,
        [FromQuery] EquipmentSortColumn sortBy = EquipmentSortColumn.InventoryNumber,
        [FromQuery] SortDirection sortDirection = SortDirection.Asc,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        CancellationToken cancellationToken = default)
    {
        var query = new EquipmentListQuery
        {
            Search = search,
            CategoryId = categoryId,
            Status = status,
            IncludeCancelled = includeCancelled,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Page = page,
        };

        return Ok(await equipmentService.ListEquipmentPageAsync(query, cancellationToken));
    }

    /// <summary>Gets one piece of equipment, cancelled or not.</summary>
    /// <param name="id">Equipment id.</param>
    [HttpGet("{id:guid}", Name = "GetEquipmentById")]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<EquipmentResponse>> GetEquipmentById(Guid id, CancellationToken cancellationToken)
    {
        var equipment = await equipmentService.GetEquipmentByIdAsync(id, cancellationToken);

        if (equipment is null)
        {
            return CreateEquipmentNotFoundProblem(id);
        }

        return Ok(equipment);
    }

    private ObjectResult CreateEquipmentNotFoundProblem(Guid id) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Záznam nenalezen",
        detail: $"Záznam s id {id} neexistuje.");
}
