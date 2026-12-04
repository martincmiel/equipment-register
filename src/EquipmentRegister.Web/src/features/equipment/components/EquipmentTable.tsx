import { Block, Edit, Restore, Visibility, WarningAmber } from '@mui/icons-material'
import {
  Chip,
  IconButton,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  TableSortLabel,
  Tooltip,
} from '@mui/material'

import { EquipmentSortColumn, SortDirection, type EquipmentListItemResponse } from '@/api/model'
import { equipmentStatusLabels } from '@/features/equipment/utils/equipmentStatusLabels'
import { formatIsoDateInCzech } from '@/lib/formatIsoDateInCzech'

const cancelledRowStyle = { '& td': { textDecoration: 'line-through', color: 'text.secondary' } }

type EquipmentTableProps = {
  items: EquipmentListItemResponse[]
  sortBy: EquipmentSortColumn
  sortDirection: SortDirection
  equipmentIdWithOpenDialog: string | null
  onSortColumnClick: (column: EquipmentSortColumn) => void
  onOpenEquipmentClick: (equipmentId: string) => void
  onCancelOrRestoreEquipmentClick: (equipment: EquipmentListItemResponse) => void
}

export function EquipmentTable({
  items,
  sortBy,
  sortDirection,
  equipmentIdWithOpenDialog,
  onSortColumnClick,
  onOpenEquipmentClick,
  onCancelOrRestoreEquipmentClick,
}: EquipmentTableProps) {
  function renderSortableHeaderCell(column: EquipmentSortColumn, label: string) {
    const isActive = sortBy === column
    const direction = sortDirection === SortDirection.Desc ? 'desc' : 'asc'
    return (
      <TableCell sortDirection={isActive ? direction : false} sx={{ whiteSpace: 'nowrap' }}>
        <TableSortLabel
          active={isActive}
          direction={isActive ? direction : 'asc'}
          onClick={() => onSortColumnClick(column)}
        >
          {label}
        </TableSortLabel>
      </TableCell>
    )
  }

  return (
    <Table size="small">
      <TableHead>
        <TableRow>
          {renderSortableHeaderCell(EquipmentSortColumn.InventoryNumber, 'Inventární číslo')}
          {renderSortableHeaderCell(EquipmentSortColumn.Name, 'Název')}
          <TableCell>Kategorie</TableCell>
          {renderSortableHeaderCell(EquipmentSortColumn.Status, 'Stav')}
          <TableCell>Přiděleno</TableCell>
          <TableCell align="right">Akce</TableCell>
        </TableRow>
      </TableHead>
      <TableBody>
        {items.map((item) => {
          const openLabel = item.isDeleted ? 'Zobrazit' : 'Detail / upravit'
          const cancelOrRestoreLabel = item.isDeleted ? 'Obnovit' : 'Zrušit'
          return (
            <TableRow
              key={item.id}
              hover
              selected={item.id === equipmentIdWithOpenDialog}
              onClick={() => onOpenEquipmentClick(item.id)}
              sx={{ cursor: 'pointer', ...(item.isDeleted ? cancelledRowStyle : {}) }}
            >
              <TableCell sx={{ whiteSpace: 'nowrap' }}>{item.inventoryNumber}</TableCell>
              {/* INV-0031's 100-character name has no space; without this the table runs off the page. */}
              <TableCell sx={{ overflowWrap: 'anywhere' }}>
                {item.name}
                {item.warrantyEndsWithin30Days && item.warrantyUntil !== null && (
                  // The text keeps the default colour: MUI's warning orange as text on white is below
                  // 4.5:1, so only the border and the icon are orange.
                  <Chip
                    size="small"
                    variant="outlined"
                    icon={<WarningAmber />}
                    label={`Záruka do ${formatIsoDateInCzech(item.warrantyUntil)}`}
                    sx={{ ml: 1, borderColor: 'warning.main', '& .MuiChip-icon': { color: 'warning.main' } }}
                  />
                )}
              </TableCell>
              <TableCell>{item.categoryName}</TableCell>
              <TableCell>{equipmentStatusLabels[item.status]}</TableCell>
              <TableCell>{item.assignedTo ?? '—'}</TableCell>
              {/* Without this, a click on Zrušit or Obnovit also reached the row and opened the
                  record's dialog under the confirmation. */}
              <TableCell
                align="right"
                sx={{ whiteSpace: 'nowrap' }}
                onClick={(event) => event.stopPropagation()}
              >
                <Tooltip title={openLabel}>
                  <IconButton
                    size="small"
                    aria-label={`${openLabel} ${item.inventoryNumber}`}
                    onClick={() => onOpenEquipmentClick(item.id)}
                  >
                    {item.isDeleted ? <Visibility fontSize="small" /> : <Edit fontSize="small" />}
                  </IconButton>
                </Tooltip>
                <Tooltip title={cancelOrRestoreLabel}>
                  <IconButton
                    size="small"
                    aria-label={`${cancelOrRestoreLabel} ${item.inventoryNumber}`}
                    onClick={() => onCancelOrRestoreEquipmentClick(item)}
                  >
                    {item.isDeleted ? <Restore fontSize="small" /> : <Block fontSize="small" />}
                  </IconButton>
                </Tooltip>
              </TableCell>
            </TableRow>
          )
        })}
      </TableBody>
    </Table>
  )
}
