using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Entities;
using EquipmentRegister.Application.Repositories;
using FluentValidation;

namespace EquipmentRegister.Application.Validation;

// Runs on a request whose text fields are already trimmed, with blank ones turned into null.
public sealed class EquipmentRequestValidator : AbstractValidator<EquipmentRequest>
{
    public EquipmentRequestValidator(ICategoryRepository categoryRepository)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.InventoryNumber)
            .NotEmpty().WithMessage("Zadejte inventární číslo.")
            // [0-9], not \d: \d also matches other scripts' digits, such as "INV-١٢٣٤".
            .Matches("^INV-[0-9]{4}$").WithMessage("Inventární číslo musí mít tvar INV-0000, například INV-0042.");

        RuleFor(request => request.Name)
            .NotEmpty().WithMessage("Zadejte název.")
            .MaximumLength(100).WithMessage("Název může mít nejvýše 100 znaků.");

        RuleFor(request => request.CategoryId)
            .NotEmpty().WithMessage("Vyberte kategorii.")
            .MustAsync(async (categoryId, cancellationToken) =>
            {
                var categories = await categoryRepository.ListCategoriesAsync(cancellationToken);
                return categories.Any(category => category.Id == categoryId);
            })
            .WithMessage("Vybraná kategorie neexistuje.");

        RuleFor(request => request.Status)
            .NotNull().WithMessage("Vyberte stav.")
            .IsInEnum().WithMessage("Neznámý stav.");

        When(request => request.Status == EquipmentStatus.Assigned, () =>
        {
            RuleFor(request => request.AssignedTo)
                .NotEmpty().WithMessage("Zadejte, komu je vybavení přiděleno.")
                .MaximumLength(100).WithMessage("Jméno může mít nejvýše 100 znaků.");

            RuleFor(request => request.AssignedDate)
                .NotNull().WithMessage("Zadejte datum přidělení.")
                .Must((request, assignedDate) => request.PurchaseDate is null || assignedDate >= request.PurchaseDate)
                .WithMessage("Datum přidělení nemůže být před datem pořízení.");
        });

        When(request => request.Status is not null && request.Status != EquipmentStatus.Assigned, () =>
        {
            RuleFor(request => request.AssignedTo)
                .Empty().WithMessage("Komu je vybavení přiděleno, se vyplňuje jen ve stavu Přiděleno.");

            RuleFor(request => request.AssignedDate)
                .Null().WithMessage("Datum přidělení se vyplňuje jen ve stavu Přiděleno.");
        });

        RuleFor(request => request.PurchaseDate)
            .NotNull().WithMessage("Zadejte datum pořízení.")
            // A lambda, so "today" is read on every validation, not once when the validator is built.
            .Must(purchaseDate => purchaseDate <= DateOnly.FromDateTime(DateTime.Now))
            .WithMessage("Datum pořízení nemůže být v budoucnosti.");

        RuleFor(request => request.WarrantyUntil)
            .Must((request, warrantyUntil) => warrantyUntil >= request.PurchaseDate)
            .WithMessage("Záruka nemůže končit před datem pořízení.")
            .When(request => request.WarrantyUntil is not null && request.PurchaseDate is not null);

        RuleFor(request => request.PurchasePrice)
            .NotNull().WithMessage("Zadejte pořizovací cenu.")
            .GreaterThanOrEqualTo(0m).WithMessage("Cena nemůže být záporná.")
            .LessThanOrEqualTo(999_999_999.99m).WithMessage("Cena může být nejvýše 999 999 999,99 Kč.")
            .Must(price => decimal.Round(price!.Value, 2) == price).WithMessage("Cena může mít nejvýše 2 desetinná místa.");

        RuleFor(request => request.Note)
            .MaximumLength(1000).WithMessage("Poznámka může mít nejvýše 1000 znaků.");
    }
}
