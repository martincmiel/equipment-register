import { Block, Edit, Restore, Visibility } from '@mui/icons-material'
import {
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

const cancelledRowStyle = { '& td': { textDecoration: 'line-through', color: 'text.secondary' } }

type EquipmentTableProps = {
  items: EquipmentListItemResponse[]
  sortBy: EquipmentSortColumn
  sortDirection: SortDirection
  onSortColumnClick: (column: EquipmentSortColumn) => void
  onOpenEquipmentClick: (equipmentId: string) => void
  onCancelOrRestoreEquipmentClick: (equipment: EquipmentListItemResponse) => void
}

export function EquipmentTable({
  items,
  sortBy,
  sortDirection,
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
            <TableRow key={item.id} sx={item.isDeleted ? cancelledRowStyle : {}}>
              <TableCell sx={{ whiteSpace: 'nowrap' }}>{item.inventoryNumber}</TableCell>
              {/* INV-0031's 100-character name has no space; without this the table runs off the page. */}
              <TableCell sx={{ overflowWrap: 'anywhere' }}>{item.name}</TableCell>
              <TableCell>{item.categoryName}</TableCell>
              <TableCell>{equipmentStatusLabels[item.status]}</TableCell>
              <TableCell>{item.assignedTo ?? '—'}</TableCell>
              <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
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
