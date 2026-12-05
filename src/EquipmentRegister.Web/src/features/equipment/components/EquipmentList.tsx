import {
  Alert,
  Box,
  Button,
  CircularProgress,
  LinearProgress,
  Paper,
  Stack,
  TablePagination,
  Typography,
} from '@mui/material'
import { keepPreviousData } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'

import { useListCategories } from '@/api/categories/categories'
import { useListEquipment } from '@/api/equipment/equipment'
import {
  EquipmentSortColumn,
  SortDirection,
  type EquipmentListItemResponse,
  type ListEquipmentParams,
} from '@/api/model'
import { CancelOrRestoreEquipmentDialog } from '@/features/equipment/components/CancelOrRestoreEquipmentDialog'
import { EquipmentFilters } from '@/features/equipment/components/EquipmentFilters'
import { EquipmentFormDialog } from '@/features/equipment/components/EquipmentFormDialog'
import { EquipmentTable } from '@/features/equipment/components/EquipmentTable'
import type { EquipmentListFilters } from '@/features/equipment/types/equipmentListFilters'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { useDialogWith } from '@/hooks/useDialogState'
import { getErrorMessageForUser } from '@/lib/getErrorMessageForUser'

export function EquipmentList() {
  const [filters, setFilters] = useState<EquipmentListFilters>({
    search: '',
    categoryId: '',
    status: '',
    includeCancelled: false,
  })
  const [sortBy, setSortBy] = useState<EquipmentSortColumn>(EquipmentSortColumn.InventoryNumber)
  const [sortDirection, setSortDirection] = useState<SortDirection>(SortDirection.Asc)
  const [page, setPage] = useState(1)
  const search = useDebouncedValue(filters.search.trim(), 300)

  const params: ListEquipmentParams = {
    ...(search !== '' ? { search } : {}),
    ...(filters.categoryId !== '' ? { categoryId: filters.categoryId } : {}),
    ...(filters.status !== '' ? { status: filters.status } : {}),
    includeCancelled: filters.includeCancelled,
    sortBy,
    sortDirection,
    page,
  }
  const equipment = useListEquipment(params, { query: { placeholderData: keepPreviousData } })
  const categories = useListCategories()
  const formDialog = useDialogWith<string>()
  // A new key per open remounts the form. Without it, reopening the same record still shows the
  // changes discarded on close.
  const [formDialogKey, setFormDialogKey] = useState(0)
  const cancelOrRestoreDialog = useDialogWith<EquipmentListItemResponse>()
  // A new key per open remounts the dialog. Without it, the next one still shows the error from the
  // last cancel or restore.
  const [cancelOrRestoreDialogKey, setCancelOrRestoreDialogKey] = useState(0)
  const rowIndexWithCancelOrRestoreDialog = useRef<number | null>(null)
  const tableBodyRef = useRef<HTMLTableSectionElement>(null)
  const searchInputRef = useRef<HTMLInputElement>(null)

  // A cancelled row leaves the list (unless cancelled ones are shown), and the button that opened
  // the confirmation goes with it, so MUI had nothing to give focus back to and it fell to the top
  // of the page. It goes to the Zrušit button of the row now in the same place instead, or to the
  // search field when no row is left.
  useEffect(() => {
    const rowIndex = rowIndexWithCancelOrRestoreDialog.current
    if (rowIndex === null || cancelOrRestoreDialog.isOpen || equipment.isFetching) return
    rowIndexWithCancelOrRestoreDialog.current = null
    if (equipment.data?.items.some((item) => item.id === cancelOrRestoreDialog.subject?.id)) return
    const rows = tableBodyRef.current?.rows ?? []
    if (rows.length === 0) {
      searchInputRef.current?.focus()
      return
    }
    const buttons = rows[Math.min(rowIndex, rows.length - 1)]?.querySelectorAll('button') ?? []
    buttons[buttons.length - 1]?.focus()
  }, [cancelOrRestoreDialog.isOpen, cancelOrRestoreDialog.subject, equipment.isFetching, equipment.data])

  // When records disappear (someone cancels them, or cancelled ones are hidden), the current page can
  // end up past the last one, which the API returns empty. Moving back during render keeps the
  // pagination from drawing a page that no longer exists.
  if (equipment.data) {
    const lastPage = Math.max(1, Math.ceil(equipment.data.totalCount / equipment.data.pageSize))
    if (page > lastPage) setPage(lastPage)
  }

  function changeFiltersAndGoToFirstPage(nextFilters: EquipmentListFilters) {
    setFilters(nextFilters)
    setPage(1)
  }

  function showOrHideCancelledOnTheSamePage(includeCancelled: boolean) {
    setFilters({ ...filters, includeCancelled })
  }

  function sortByColumnOrToggleDirection(column: EquipmentSortColumn) {
    if (column === sortBy) {
      setSortDirection(sortDirection === SortDirection.Asc ? SortDirection.Desc : SortDirection.Asc)
    } else {
      setSortBy(column)
      setSortDirection(SortDirection.Asc)
    }
    setPage(1)
  }

  function openFormDialog(equipmentId: string) {
    setFormDialogKey((key) => key + 1)
    formDialog.open(equipmentId)
  }

  function openCancelOrRestoreDialog(item: EquipmentListItemResponse) {
    setCancelOrRestoreDialogKey((key) => key + 1)
    rowIndexWithCancelOrRestoreDialog.current = equipment.data?.items.indexOf(item) ?? null
    cancelOrRestoreDialog.open(item)
  }

  let equipmentIdWithOpenDialog: string | null = null
  if (formDialog.isOpen) equipmentIdWithOpenDialog = formDialog.subject
  else if (cancelOrRestoreDialog.isOpen) equipmentIdWithOpenDialog = cancelOrRestoreDialog.subject?.id ?? null

  const isFilteredOrSearched =
    params.search !== undefined || params.categoryId !== undefined || params.status !== undefined

  return (
    <Stack spacing={3}>
      <EquipmentFilters
        filters={filters}
        categories={categories.data ?? []}
        onFiltersChange={changeFiltersAndGoToFirstPage}
        onIncludeCancelledChange={showOrHideCancelledOnTheSamePage}
        searchInputRef={searchInputRef}
      />

      {equipment.isError && (
        <Alert
          severity="error"
          action={
            <Button color="inherit" size="small" onClick={() => void equipment.refetch()}>
              Zkusit znovu
            </Button>
          }
        >
          {getErrorMessageForUser(equipment.error)}
        </Alert>
      )}

      {equipment.isPending && <CircularProgress sx={{ alignSelf: 'center' }} />}

      {equipment.data && equipment.data.items.length === 0 && (
        <Typography color="text.secondary">
          {isFilteredOrSearched
            ? 'Hledání a filtrům neodpovídá žádné vybavení.'
            : 'Zatím tu není žádné vybavení.'}
        </Typography>
      )}

      {equipment.data && equipment.data.items.length > 0 && (
        <Paper variant="outlined">
          <Box sx={{ height: 4 }}>{equipment.isFetching && <LinearProgress />}</Box>
          <EquipmentTable
            items={equipment.data.items}
            pageSize={equipment.data.pageSize}
            sortBy={sortBy}
            sortDirection={sortDirection}
            equipmentIdWithOpenDialog={equipmentIdWithOpenDialog}
            onSortColumnClick={sortByColumnOrToggleDirection}
            onOpenEquipmentClick={openFormDialog}
            onCancelOrRestoreEquipmentClick={openCancelOrRestoreDialog}
            tableBodyRef={tableBodyRef}
          />
          <TablePagination
            component="div"
            count={equipment.data.totalCount}
            page={page - 1}
            rowsPerPage={equipment.data.pageSize}
            rowsPerPageOptions={[]}
            onPageChange={(_event, zeroBasedPage) => setPage(zeroBasedPage + 1)}
          />
        </Paper>
      )}

      {formDialog.hasOpened && (
        <EquipmentFormDialog
          key={formDialogKey}
          open={formDialog.isOpen}
          equipmentId={formDialog.subject}
          onClose={formDialog.close}
        />
      )}

      {/* Without the prefix, this key and the form dialog's were both 1 after one open of each, and
          React warned about two siblings with the same key. */}
      {cancelOrRestoreDialog.subject !== null && (
        <CancelOrRestoreEquipmentDialog
          key={`cancel-or-restore-${cancelOrRestoreDialogKey}`}
          open={cancelOrRestoreDialog.isOpen}
          equipment={cancelOrRestoreDialog.subject}
          onClose={cancelOrRestoreDialog.close}
        />
      )}
    </Stack>
  )
}
