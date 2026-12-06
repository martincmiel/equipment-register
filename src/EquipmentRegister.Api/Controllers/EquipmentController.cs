using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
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
        string? search,
        Guid? categoryId,
        EquipmentStatus? status,
        bool includeCancelled = false,
        EquipmentSortColumn sortBy = EquipmentSortColumn.InventoryNumber,
        SortDirection sortDirection = SortDirection.Asc,
        [Range(1, int.MaxValue)] int page = 1,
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

    /// <summary>Creates equipment. The server sets the id, version 1 and the update time.</summary>
    /// <param name="request">The new equipment.</param>
    [HttpPost(Name = "CreateEquipment")]
    [Consumes("application/json")]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<EquipmentResponse>> CreateEquipment(
        EquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var (outcome, equipment, errors) = await equipmentService.CreateEquipmentAsync(request, cancellationToken);

        return outcome switch
        {
            CreateEquipmentOutcome.Created => CreatedAtAction(
                nameof(GetEquipmentById),
                new { id = (equipment ?? throw new UnreachableException()).Id },
                equipment),
            CreateEquipmentOutcome.Invalid => CreateValidationProblem(errors ?? throw new UnreachableException()),
        };
    }

    /// <summary>
    /// Updates equipment. The request carries the version the client last read; if the record has
    /// changed since, nothing is saved and the response is 409.
    /// </summary>
    /// <param name="id">Equipment id.</param>
    /// <param name="request">The changed equipment and the version it was read at.</param>
    [HttpPut("{id:guid}", Name = "UpdateEquipment")]
    [Consumes("application/json")]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<EquipmentResponse>> UpdateEquipment(
        Guid id,
        UpdateEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var (outcome, equipment, errors) = await equipmentService.UpdateEquipmentAsync(id, request, cancellationToken);

        return outcome switch
        {
            UpdateEquipmentOutcome.Updated => Ok(equipment),
            UpdateEquipmentOutcome.Invalid => CreateValidationProblem(errors ?? throw new UnreachableException()),
            UpdateEquipmentOutcome.NotFound => CreateEquipmentNotFoundProblem(id),
            UpdateEquipmentOutcome.Cancelled => CreateCancelledEquipmentIsReadOnlyProblem(),
            UpdateEquipmentOutcome.VersionConflict => CreateVersionConflictProblem(),
        };
    }

    /// <summary>
    /// Cancels equipment: it leaves the default list, but GET still returns it and it can be restored.
    /// Assigned equipment can't be cancelled.
    /// </summary>
    /// <param name="id">Equipment id.</param>
    /// <param name="request">The version the client last read.</param>
    [HttpPost("{id:guid}/cancel", Name = "CancelEquipment")]
    [Consumes("application/json")]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<EquipmentResponse>> CancelEquipment(
        Guid id,
        CancelOrRestoreEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var (outcome, equipment) = await equipmentService.CancelEquipmentAsync(id, request, cancellationToken);

        return outcome switch
        {
            CancelEquipmentOutcome.Cancelled => Ok(equipment),
            CancelEquipmentOutcome.NotFound => CreateEquipmentNotFoundProblem(id),
            CancelEquipmentOutcome.VersionConflict => CreateVersionConflictProblem(),
            CancelEquipmentOutcome.AlreadyCancelled => CreateEquipmentAlreadyCancelledProblem(),
            CancelEquipmentOutcome.Assigned => CreateAssignedEquipmentCannotBeCancelledProblem(),
        };
    }

    /// <summary>Restores cancelled equipment: it's back in the default list and can be edited again.</summary>
    /// <param name="id">Equipment id.</param>
    /// <param name="request">The version the client last read.</param>
    [HttpPost("{id:guid}/restore", Name = "RestoreEquipment")]
    [Consumes("application/json")]
    [ProducesResponseType<EquipmentResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<EquipmentResponse>> RestoreEquipment(
        Guid id,
        CancelOrRestoreEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var (outcome, equipment) = await equipmentService.RestoreEquipmentAsync(id, request, cancellationToken);

        return outcome switch
        {
            RestoreEquipmentOutcome.Restored => Ok(equipment),
            RestoreEquipmentOutcome.NotFound => CreateEquipmentNotFoundProblem(id),
            RestoreEquipmentOutcome.VersionConflict => CreateVersionConflictProblem(),
            RestoreEquipmentOutcome.NotCancelled => CreateEquipmentNotCancelledProblem(),
        };
    }

    private ActionResult CreateValidationProblem(IDictionary<string, string[]> errors)
    {
        foreach (var (field, messages) in errors)
        {
            foreach (var message in messages)
            {
                ModelState.AddModelError(field, message);
            }
        }

        return ValidationProblem(title: "Neplatné údaje", modelStateDictionary: ModelState);
    }

    private ObjectResult CreateEquipmentNotFoundProblem(Guid id) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Záznam nenalezen",
        detail: $"Záznam s id {id} neexistuje.");

    private ObjectResult CreateCancelledEquipmentIsReadOnlyProblem() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Záznam je zrušený",
        detail: "Zrušený záznam nelze upravit. Nejdřív ho obnovte.");

    private ObjectResult CreateVersionConflictProblem() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Záznam se mezitím změnil",
        detail: "Záznam mezitím změnil někdo jiný. Načtěte aktuální verzi a zkuste to znovu.");

    private ObjectResult CreateEquipmentAlreadyCancelledProblem() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Záznam je už zrušený",
        detail: "Zrušit lze jen aktivní záznam.");

    private ObjectResult CreateAssignedEquipmentCannotBeCancelledProblem() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Přidělené vybavení nelze zrušit",
        detail: "Vybavení je přidělené zaměstnanci. Nejdřív změňte jeho stav, například na Skladem.");

    private ObjectResult CreateEquipmentNotCancelledProblem() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Záznam není zrušený",
        detail: "Obnovit lze jen zrušený záznam.");
}
