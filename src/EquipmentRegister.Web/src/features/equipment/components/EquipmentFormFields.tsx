import { Grid, InputAdornment, MenuItem, TextField } from '@mui/material'
import { useController, useWatch, type Control, type UseControllerReturn } from 'react-hook-form'

import { EquipmentStatus, type CategoryResponse } from '@/api/model'
import type { EquipmentFormValues } from '@/features/equipment/types/equipmentFormValues'
import type { ValidatedEquipmentFormValues } from '@/features/equipment/types/validatedEquipmentFormValues'
import { equipmentStatusLabels } from '@/features/equipment/utils/equipmentStatusLabels'

const shrunkLabel = { inputLabel: { shrink: true } }

type EquipmentFormFieldsProps = {
  control: Control<EquipmentFormValues, unknown, ValidatedEquipmentFormValues>
  categories: CategoryResponse[]
  isReadOnly: boolean
}

export function EquipmentFormFields({ control, categories, isReadOnly }: EquipmentFormFieldsProps) {
  const inventoryNumber = useController({ control, name: 'inventoryNumber' })
  const name = useController({ control, name: 'name' })
  const categoryId = useController({ control, name: 'categoryId' })
  // React Hook Form re-validates only the changed field and its deps. Without these, switching from
  // Přiděleno to Skladem leaves "Zadejte, komu…" under a field that is no longer required.
  const status = useController({ control, name: 'status', rules: { deps: ['assignedTo', 'assignedDate'] } })
  const assignedTo = useController({ control, name: 'assignedTo' })
  const assignedDate = useController({ control, name: 'assignedDate' })
  const purchaseDate = useController({
    control,
    name: 'purchaseDate',
    rules: { deps: ['assignedDate', 'warrantyUntil'] },
  })
  const purchasePrice = useController({ control, name: 'purchasePrice' })
  const warrantyUntil = useController({ control, name: 'warrantyUntil' })
  const note = useController({ control, name: 'note' })
  const isAssigned = useWatch({ control, name: 'status' }) === EquipmentStatus.Assigned

  function getTextFieldProps({ field, fieldState }: UseControllerReturn<EquipmentFormValues>) {
    return {
      name: field.name,
      value: field.value,
      onChange: field.onChange,
      onBlur: field.onBlur,
      inputRef: field.ref,
      disabled: isReadOnly,
      error: fieldState.invalid,
      helperText: fieldState.error?.message,
      fullWidth: true,
    }
  }

  return (
    <Grid container spacing={2}>
      <Grid size={{ xs: 12, sm: 4 }}>
        <TextField
          label="Inventární číslo"
          placeholder="INV-0042"
          required
          autoFocus={!isReadOnly}
          // Only shown in capitals; the schema's toUpperCase sends them in capitals.
          sx={{ '& input': { textTransform: 'uppercase' } }}
          {...getTextFieldProps(inventoryNumber)}
          helperText={
            inventoryNumber.fieldState.error?.message ??
            (isReadOnly ? undefined : 'Ze štítku na zařízení')
          }
        />
      </Grid>
      <Grid size={{ xs: 12, sm: 8 }}>
        <TextField label="Název" required {...getTextFieldProps(name)} />
      </Grid>
      <Grid size={{ xs: 12, sm: 6 }}>
        <TextField select label="Kategorie" required {...getTextFieldProps(categoryId)}>
          {categories.map((category) => (
            <MenuItem key={category.id} value={category.id}>
              {category.name}
            </MenuItem>
          ))}
        </TextField>
      </Grid>
      <Grid size={{ xs: 12, sm: 6 }}>
        <TextField select label="Stav" required {...getTextFieldProps(status)}>
          {Object.values(EquipmentStatus).map((value) => (
            <MenuItem key={value} value={value}>
              {equipmentStatusLabels[value]}
            </MenuItem>
          ))}
        </TextField>
      </Grid>
      {isAssigned && (
        <>
          <Grid size={{ xs: 12, sm: 6 }}>
            <TextField label="Přiděleno (komu)" required {...getTextFieldProps(assignedTo)} />
          </Grid>
          <Grid size={{ xs: 12, sm: 6 }}>
            <TextField
              label="Datum přidělení"
              type="date"
              required
              slotProps={shrunkLabel}
              {...getTextFieldProps(assignedDate)}
            />
          </Grid>
        </>
      )}
      <Grid size={{ xs: 12, sm: 6 }}>
        <TextField
          label="Datum pořízení"
          type="date"
          required
          slotProps={shrunkLabel}
          {...getTextFieldProps(purchaseDate)}
        />
      </Grid>
      <Grid size={{ xs: 12, sm: 6 }}>
        <TextField
          label="Pořizovací cena"
          required
          slotProps={{
            input: { endAdornment: <InputAdornment position="end">Kč</InputAdornment> },
            htmlInput: { inputMode: 'decimal' },
          }}
          {...getTextFieldProps(purchasePrice)}
        />
      </Grid>
      <Grid size={{ xs: 12, sm: 6 }}>
        <TextField label="Záruka do" type="date" slotProps={shrunkLabel} {...getTextFieldProps(warrantyUntil)} />
      </Grid>
      <Grid size={12}>
        <TextField label="Poznámka" multiline minRows={3} {...getTextFieldProps(note)} />
      </Grid>
    </Grid>
  )
}
