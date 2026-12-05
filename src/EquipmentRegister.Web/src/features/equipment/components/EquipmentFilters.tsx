import { FormControlLabel, MenuItem, Stack, Switch, TextField } from '@mui/material'
import type { Ref } from 'react'

import { EquipmentStatus, type CategoryResponse } from '@/api/model'
import type { EquipmentListFilters } from '@/features/equipment/types/equipmentListFilters'
import { equipmentStatusLabels } from '@/features/equipment/utils/equipmentStatusLabels'

type EquipmentFiltersProps = {
  filters: EquipmentListFilters
  categories: CategoryResponse[]
  onFiltersChange: (filters: EquipmentListFilters) => void
  onIncludeCancelledChange: (includeCancelled: boolean) => void
  searchInputRef: Ref<HTMLInputElement>
}

export function EquipmentFilters({
  filters,
  categories,
  onFiltersChange,
  onIncludeCancelledChange,
  searchInputRef,
}: EquipmentFiltersProps) {
  return (
    <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ alignItems: { md: 'center' } }}>
      <TextField
        label="Hledat"
        placeholder="Inventární číslo nebo název"
        type="search"
        size="small"
        value={filters.search}
        inputRef={searchInputRef}
        onChange={(event) => onFiltersChange({ ...filters, search: event.target.value })}
        sx={{ minWidth: 280 }}
      />
      <TextField
        select
        label="Kategorie"
        size="small"
        value={filters.categoryId}
        onChange={(event) => onFiltersChange({ ...filters, categoryId: event.target.value })}
        slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}
        sx={{ minWidth: 200 }}
      >
        <MenuItem value="">Všechny</MenuItem>
        {categories.map((category) => (
          <MenuItem key={category.id} value={category.id}>
            {category.name}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        select
        label="Stav"
        size="small"
        value={filters.status}
        onChange={(event) =>
          onFiltersChange({ ...filters, status: event.target.value as EquipmentStatus | '' })
        }
        slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}
        sx={{ minWidth: 160 }}
      >
        <MenuItem value="">Všechny</MenuItem>
        {Object.values(EquipmentStatus).map((status) => (
          <MenuItem key={status} value={status}>
            {equipmentStatusLabels[status]}
          </MenuItem>
        ))}
      </TextField>
      <FormControlLabel
        control={
          <Switch
            checked={filters.includeCancelled}
            onChange={(event) => onIncludeCancelledChange(event.target.checked)}
          />
        }
        label="Zobrazit zrušené"
      />
    </Stack>
  )
}
