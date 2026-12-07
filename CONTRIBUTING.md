# Contributing

How to find your way around and make the common changes. How to run and test the app is in the
README.

## Finding things

- **Something on screen:** search the code for its Czech text. Labels and messages appear exactly as
  on screen, in the SPA and in the API. The pager's texts ("Řádků na stránce") are MUI's own, from
  the `csCZ` locale in `src/app/theme.ts`.
- **A request in the browser's Network tab:** the generated hook is named after the endpoint's
  `Name` in the controller (`ListEquipment` → `useListEquipment`). Find its usages to reach the
  component.
- **A prop named `on…`:** it's passed in by the parent. Find the references of the prop in the
  component's `…Props` type; the list includes the line in the parent that passes it.
- **A new field or option:** follow an existing one of the same kind (`Note` for optional text,
  `categoryId` for a list filter) and change the same places.

Where the logic is:

| | Backend | Frontend |
|---|---|---|
| Endpoints | `Api/Controllers/EquipmentController.cs` | `src/api/` (generated, don't edit) |
| Rules | `Application/Validation/EquipmentRequestValidator.cs` | `features/equipment/utils/equipmentFormSchema.ts` |
| Operations | `Application/Services/EquipmentService.cs` | `EquipmentFormDialog.tsx`, `CancelOrRestoreEquipmentDialog.tsx` |
| List | `Persistence/JsonEquipmentRepository.cs` | `EquipmentList.tsx` (state, request), `EquipmentFilters.tsx`, `EquipmentTable.tsx` |
| Mapping | `Application/Services/EquipmentMapping.cs` | `features/equipment/utils/equipmentFormMapping.ts` |
| Messages for 404 and 409 | the `Create…Problem` methods at the end of the controller | shown as the API sends them |
| Checks at startup | `Api/StartupDataCheck.cs` | |

## After changing the API

1. Build the API. The build rewrites `docs/openapi.json`. A running API locks `bin/Debug`: stop it
   first, or build with `-c Release`.
2. Regenerate the SPA's client:
   ```bash
   cd src/EquipmentRegister.Web
   npm run generate-api-client
   ```
   TypeScript then points at the places in the SPA that need the change.
3. Restart the API to try it in the browser; Vite reloads the SPA by itself.

Commit `docs/openapi.json` and `src/api/` with the change.

## Common changes

### A validation rule

- **Backend:** `EquipmentRequestValidator`. A rule only for Přiděleno goes inside the
  `When(… Assigned …)` block. "Today" goes inside the lambda (`Must(date => date <=
  DateOnly.FromDateTime(DateTime.Now))`), so it's read on every request. A test in
  `CreateEquipmentTests` or `UpdateEquipmentTests`, next to a similar one.
- **Frontend:** `equipmentFormSchema.ts`, with the same Czech message. One field: a check in its
  chain. Comparing fields: its `get…Error` function; `getAssignedToError` and
  `getAssignedDateError` run only for Přiděleno. "Today" is `getTodayAsLocalIsoDate()`, called inside
  the function. If the rule depends on another field, add it to that field's `deps` in
  `EquipmentFormFields.tsx`, or the error stays after the other field changes.

### A list filter, or a field the search looks in

- **Backend:** a parameter of `ListEquipment` in the controller (with a `<param>` line for OpenAPI),
  a property in `EquipmentListQuery`, a `.Where` in `JsonEquipmentRepository.ListEquipmentPageAsync`,
  a test in `ListEquipmentTests`. For the search, only the `.Where`, compared through
  `RemoveDiacriticsAndLowercase` like the others. A nullable field (such as `AssignedTo`) needs its
  own null check inside the `||` chain.
- **Frontend:** regenerate the client, then:
  - `types/equipmentListFilters.ts` (TypeScript then marks the `useState` in `EquipmentList.tsx`);
  - `params` in `EquipmentList.tsx`, sent only when not empty, like `categoryId`. The request's
    cache key is built from `params`, so caching needs nothing more;
  - the input in `EquipmentFilters.tsx`, calling `onFiltersChange` (goes back to page 1). A text
    filter should wait for typing to stop, like the search (`useDebouncedValue`).

  For the search, only its placeholder.

### A sortable column

- **Backend:** a value in `EquipmentSortColumn`. The build then fails in the repository's sort
  `switch` until it gets an arm. Text compares with `CzechStringComparer.IgnoreCase` (Č after C),
  codes with `StringComparer.Ordinal`. A test case in `ListEquipmentTests` (`[InlineData]`).
- **Frontend:** regenerate the client, then `renderSortableHeaderCell` for the column's header in
  `EquipmentTable.tsx`.

### A new column in the list

- **Backend:** a field in `EquipmentListItemResponse` and in `MapEquipmentToListItemResponse`.
- **Frontend:** regenerate the client, then in `EquipmentTable.tsx`: the header cell, the row cell,
  and a `<col>` width. The table has fixed column widths, so also raise its `minWidth` by the new
  column's width.

### A new stored field

- **Backend:**
  - `EquipmentRequest`, `EquipmentResponse` and `Equipment`, the validator, and in the service
    `TrimOrNullIfBlank` for text.
  - In `Equipment` the field must not be `required` (the records saved before it have no such key),
    and it needs `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`. Without it, the
    next save writes `"…": null` into every record in the file.
  - The compiler marks `MapEquipmentToResponse` (CS9035), but not `MapValidRequestToNewEquipment`
    and `MapValidRequestToUpdatedEquipment`.
  - `GetEquipmentByIdTests.Equipment_comes_back_with_every_field` lists every field; add it there.
- **Frontend:** regenerate the client, then `equipmentFormSchema.ts`, `equipmentFormMapping.ts`
  (both directions) and the input in `EquipmentFormFields.tsx`. The server's errors for the field
  then appear at it by themselves.

### A new status

- **Backend:** a value in `EquipmentStatus`, the next power of two (16). Statuses sort by value, so
  it sorts last. `ListEquipmentTests` uses `status=Lost` as an example of an unknown status; if
  that's the new status's name, change the example.
- **Frontend:** regenerate the client. TypeScript then marks `equipmentStatusLabels.ts` until it gets
  a Czech label. Both status dropdowns are built from the generated list.

### A rule that refuses an operation (409)

- **Backend:** a value in the operation's outcome enum (for example `CancelEquipmentOutcome`), the
  check and `LogRefusedChange` in `EquipmentService`, and in the controller an arm and a
  `Create…Problem` method with a Czech title and detail. The controller's `switch` has no `_` arm,
  so the build fails until the new outcome is handled. A test in the operation's test class.
- **Frontend:** nothing. The cancel and restore confirmation shows the API's message; the form shows
  it with "Načíst znovu", as for any 409.

### A new endpoint

- **Backend:** an action in the controller with `Name = "…"` (it becomes the hook's name), an XML
  summary and a `ProducesResponseType` for each status (they become the generated types). A method
  in the service. For new data, a method in `IEquipmentRepository` first: the compiler (CS0535) then
  points at `JsonEquipmentRepository`, where reads go through `ReadAllEquipmentAsync`, which takes
  the lock.
  - Give a new route under `/api/equipment` a fixed prefix (`by-inventory-number/{…}`). A bare
    `{inventoryNumber}` also catches `/api/equipment/<anything>`, which is a 404 today, and
    `Id_that_is_not_a_guid_is_not_found` fails.
- **Frontend:** regenerate the client and use the new hook.

### Small settings

- Page size: `EquipmentService.PageSize`. The table reads it from the response; two tests in
  `ListEquipmentTests` count 10 records.
- Warranty highlight: `IsWarrantyEndingWithin30Days` in `EquipmentService`.
- Default filters, sort and page: the `useState` calls at the top of `EquipmentList.tsx`.

## Traps

- A nullable warning on a field from the data is a bug: most records have no `AssignedTo`, so
  calling a method on it throws, and the request becomes a 500.
- Changing a message or a label: the tests and the E2E tests (`src/EquipmentRegister.Web/e2e/`)
  check some of them word for word, so search those for the old text too.
- A rule changed only on one side: the form and the server then disagree. If only the server has
  it, the user sees the error only after a save is sent; if only the form has it, the API still
  accepts the value.
- The app writes `data/` directly. After trying something in the browser, `git checkout -- data`
  before committing.
- The tests use their own copy of the data in `tests/EquipmentRegister.Api.Tests/data/`, not
  `data/`.
