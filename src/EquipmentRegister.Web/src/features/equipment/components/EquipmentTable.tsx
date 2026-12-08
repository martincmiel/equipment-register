import Block from '@mui/icons-material/Block'
import Edit from '@mui/icons-material/Edit'
import Restore from '@mui/icons-material/Restore'
import Visibility from '@mui/icons-material/Visibility'
import WarningAmber from '@mui/icons-material/WarningAmber'
import {
  Box,
  Chip,
  IconButton,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TableSortLabel,
  Tooltip,
} from '@mui/material'
import type { Ref } from 'react'

import { EquipmentSortColumn, SortDirection, type EquipmentListItemResponse } from '@/api/model'
import { equipmentStatusLabels } from '@/features/equipment/utils/equipmentStatusLabels'
import { formatIsoDateInCzech } from '@/lib/formatIsoDateInCzech'

const cancelledRowStyle = { '& td': { textDecoration: 'line-through', color: 'text.secondary' } }
// What MUI's small table gives the header and a one-line row (the icon buttons set the row's height).
const headerRowHeight = 38
const oneLineRowHeight = 43

type EquipmentTableProps = {
  items: EquipmentListItemResponse[]
  pageSize: number
  sortBy: EquipmentSortColumn
  sortDirection: SortDirection
  equipmentIdWithOpenDialog: string | null
  onSortColumnClick: (column: EquipmentSortColumn) => void
  onOpenEquipmentClick: (equipmentId: string) => void
  onCancelOrRestoreEquipmentClick: (equipment: EquipmentListItemResponse) => void
  tableBodyRef: Ref<HTMLTableSectionElement>
}

export function EquipmentTable({
  items,
  pageSize,
  sortBy,
  sortDirection,
  equipmentIdWithOpenDialog,
  onSortColumnClick,
  onOpenEquipmentClick,
  onCancelOrRestoreEquipmentClick,
  tableBodyRef,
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
    // At least one page of one-line rows tall, so the pager doesn't move up on a shorter last page.
    <TableContainer sx={{ minHeight: headerRowHeight + pageSize * oneLineRowHeight }}>
      <Table
        size="small"
        // Fixed layout, or each page sizes the columns to its own rows and they jump when paging.
        // overflowWrap breaks words with no space, such as INV-0031's 100-character name.
        sx={{ tableLayout: 'fixed', minWidth: 900, '& td': { overflowWrap: 'anywhere' } }}
      >
        <colgroup>
          <col style={{ width: 160 }} />
          <col />
          <col style={{ width: 150 }} />
          <col style={{ width: 100 }} />
          <col style={{ width: 180 }} />
          <col style={{ width: 100 }} />
        </colgroup>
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
        <TableBody ref={tableBodyRef}>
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
                <TableCell>
                  <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', columnGap: 1, rowGap: 0.5 }}>
                    {item.name}
                    {item.warrantyEndsWithin30Days && item.warrantyUntil !== null && (
                      // The text keeps the default colour: MUI's warning orange as text on white is below
                      // 4.5:1, so only the border and the icon are orange.
                      <Chip
                        size="small"
                        variant="outlined"
                        icon={<WarningAmber />}
                        label={`Záruka do ${formatIsoDateInCzech(item.warrantyUntil)}`}
                        sx={{ borderColor: 'warning.main', '& .MuiChip-icon': { color: 'warning.main' } }}
                      />
                    )}
                  </Box>
                </TableCell>
                <TableCell>{item.categoryName}</TableCell>
                <TableCell>{equipmentStatusLabels[item.status]}</TableCell>
                <TableCell>{item.assignedTo ?? '—'}</TableCell>
                {/* Clicks on Zrušit or Obnovit must not reach the row, which would open the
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
    </TableContainer>
  )
}
