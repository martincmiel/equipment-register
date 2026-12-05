import { zodResolver } from '@hookform/resolvers/zod'
import {
  Alert,
  Button,
  CircularProgress,
  DialogActions,
  DialogContent,
  Stack,
  Typography,
} from '@mui/material'
import { isAxiosError } from 'axios'
import { useEffect, useRef, useState } from 'react'
import { useForm } from 'react-hook-form'

import { useListCategories } from '@/api/categories/categories'
import {
  useCreateEquipment,
  useGetEquipmentById,
  useUpdateEquipment,
} from '@/api/equipment/equipment'
import type { EquipmentResponse } from '@/api/model'
import { ConfirmActionDialog } from '@/components/ConfirmActionDialog'
import { Dialog } from '@/components/Dialog'
import { EquipmentFormFields } from '@/features/equipment/components/EquipmentFormFields'
import type { ValidatedEquipmentFormValues } from '@/features/equipment/types/validatedEquipmentFormValues'
import {
  mapEquipmentToFormValues,
  mapFormValuesToEquipmentRequest,
} from '@/features/equipment/utils/equipmentFormMapping'
import { equipmentFormSchema } from '@/features/equipment/utils/equipmentFormSchema'
import { isEquipmentFormField } from '@/features/equipment/utils/isEquipmentFormField'
import { useDialogState } from '@/hooks/useDialogState'
import { formatIsoDateTimeInCzech } from '@/lib/formatIsoDateTimeInCzech'
import { getErrorMessageForUser } from '@/lib/getErrorMessageForUser'
import { getValidationErrorsByField } from '@/lib/getValidationErrorsByField'

type EquipmentFormDialogProps = {
  open: boolean
  /** `null` creates a new record. */
  equipmentId: string | null
  onClose: () => void
}

export function EquipmentFormDialog({ open, equipmentId, onClose }: EquipmentFormDialogProps) {
  const categories = useListCategories()
  const equipmentQuery = useGetEquipmentById(equipmentId ?? '', {
    query: {
      enabled: equipmentId !== null,
      refetchOnMount: 'always',
    },
  })
  // The record the form edits: taken from the first response after the dialog opens, then replaced
  // only by "Načíst znovu". When the form followed the query's data, a reopened record showed the
  // cached copy at once, and the fresh one replaced what the user had typed meanwhile.
  const [editedEquipment, setEditedEquipment] = useState<EquipmentResponse | null>(null)
  if (
    editedEquipment === null &&
    equipmentQuery.isSuccess &&
    equipmentQuery.isFetchedAfterMount &&
    !equipmentQuery.isFetching
  ) {
    setEditedEquipment(equipmentQuery.data)
  }
  const createEquipment = useCreateEquipment()
  const updateEquipment = useUpdateEquipment()
  const discardChangesConfirmation = useDialogState()

  const {
    control,
    handleSubmit,
    reset,
    setError,
    setFocus,
    formState: { isDirty, isSubmitting },
  } = useForm({
    resolver: zodResolver(equipmentFormSchema),
    defaultValues: mapEquipmentToFormValues(null),
    ...(editedEquipment ? { values: mapEquipmentToFormValues(editedEquipment) } : {}),
  })

  const isReadOnly = editedEquipment?.isDeleted === true
  const loadError = categories.error ?? equipmentQuery.error
  const isLoading = categories.isPending || (equipmentId !== null && editedEquipment === null)
  const isFormShown = loadError === null && !isLoading
  const saveError = createEquipment.error ?? updateEquipment.error
  const isSaveErrorShownAtFields = Object.keys(getValidationErrorsByField(saveError)).some(isEquipmentFormField)
  const isConflict = isAxiosError(saveError) && saveError.response?.status === 409

  // After "Načíst znovu" the alert goes away with the button that had focus, so focus fell to the
  // dialog itself. Not setFocus right after reset: reset forgets the fields' elements until they
  // render again, so it did nothing.
  const shouldFocusFirstFieldAfterRender = useRef(false)
  useEffect(() => {
    if (!shouldFocusFirstFieldAfterRender.current) return
    shouldFocusFirstFieldAfterRender.current = false
    setFocus('inventoryNumber')
  }, [editedEquipment, setFocus])

  async function saveAndClose(values: ValidatedEquipmentFormValues) {
    const request = mapFormValuesToEquipmentRequest(values)
    try {
      // For an existing record the form is shown only once it has loaded, so `editedEquipment` is set.
      if (editedEquipment) {
        await updateEquipment.mutateAsync({
          id: editedEquipment.id,
          data: { ...request, version: editedEquipment.version },
        })
      } else {
        await createEquipment.mutateAsync({ data: request })
      }
      onClose()
    } catch (error) {
      const fieldErrors = Object.entries(getValidationErrorsByField(error))
      for (const [field, message] of fieldErrors) {
        if (isEquipmentFormField(field)) setError(field, { message })
      }
      // Uložit is disabled while saving, so focus left it and stayed on the dialog itself.
      const firstField = fieldErrors.map(([field]) => field).find(isEquipmentFormField)
      if (firstField) setFocus(firstField)
    }
  }

  async function loadNewerVersion() {
    updateEquipment.reset()
    const result = await equipmentQuery.refetch()
    if (result.isSuccess) {
      setEditedEquipment(result.data)
      // `values` resets the form only when the field values differ. After someone saved without
      // changing any, the draft stayed on screen and the next save sent it with the newer version.
      reset(mapEquipmentToFormValues(result.data))
      shouldFocusFirstFieldAfterRender.current = true
    }
  }

  function closeUnlessUnsavedChanges() {
    if (isSubmitting) return
    if (isDirty) discardChangesConfirmation.open()
    else onClose()
  }

  let title = 'Upravit záznam'
  if (equipmentId === null) title = 'Nový záznam'
  else if (isReadOnly) title = 'Zrušený záznam'

  return (
    <>
      {/* Before the form's dialog: "Zahodit změny" closes both at once, and each puts focus back
          where it was when it opened, in this order. After the form's dialog, this one went last and
          put focus into the closing form, so it fell to the top of the page. */}
      <ConfirmActionDialog
        open={discardChangesConfirmation.isOpen}
        onClose={discardChangesConfirmation.close}
        onConfirm={() => {
          discardChangesConfirmation.close()
          onClose()
        }}
        title="Zahodit změny?"
        message="Formulář má neuložené změny. Když ho zavřete, ztratí se."
        confirmLabel="Zahodit změny"
      />

      <Dialog
        open={open}
        onClose={closeUnlessUnsavedChanges}
        title={title}
        closeOnBackdropClick={isReadOnly}
        maxWidth="sm"
        fullWidth
      >
        <form noValidate onSubmit={handleSubmit(saveAndClose)}>
          <DialogContent>
            <Stack spacing={2}>
              {loadError !== null && <Alert severity="error">{getErrorMessageForUser(loadError)}</Alert>}
              {loadError === null && isLoading && (
                <CircularProgress aria-label="Načítání" sx={{ alignSelf: 'center' }} />
              )}
              {isFormShown && isReadOnly && (
                <Alert severity="info">
                  {editedEquipment?.deletedAt
                    ? `Zrušeno ${formatIsoDateTimeInCzech(editedEquipment.deletedAt)}. `
                    : ''}
                  Zrušený záznam nelze upravit. Nejdřív ho obnovte.
                </Alert>
              )}
              {saveError !== null && !isSaveErrorShownAtFields && (
                <Alert
                  severity="error"
                  action={
                    isConflict && (
                      // Without autoFocus, focus stayed on the dialog itself: it had left Uložit,
                      // which is disabled while saving.
                      <Button autoFocus color="inherit" size="small" onClick={() => void loadNewerVersion()}>
                        Načíst znovu
                      </Button>
                    )
                  }
                >
                  {getErrorMessageForUser(saveError)}
                </Alert>
              )}
              {isFormShown && (
                <EquipmentFormFields
                  control={control}
                  categories={categories.data ?? []}
                  isReadOnly={isReadOnly}
                />
              )}
              {isFormShown && editedEquipment && (
                <Typography variant="body2" color="text.secondary">
                  ID {editedEquipment.id} · verze {editedEquipment.version} · změněno{' '}
                  {formatIsoDateTimeInCzech(editedEquipment.updatedAt)}
                </Typography>
              )}
            </Stack>
          </DialogContent>
          <DialogActions>
            <Button onClick={closeUnlessUnsavedChanges} disabled={isSubmitting}>
              Zavřít
            </Button>
            {isFormShown && !isReadOnly && (
              <Button type="submit" variant="contained" loading={isSubmitting}>
                Uložit
              </Button>
            )}
          </DialogActions>
        </form>
      </Dialog>
    </>
  )
}
