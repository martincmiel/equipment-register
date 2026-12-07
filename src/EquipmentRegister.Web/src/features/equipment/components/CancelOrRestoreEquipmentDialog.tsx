import { useQueryClient } from '@tanstack/react-query'

import { useCancelEquipment, useRestoreEquipment } from '@/api/equipment/equipment'
import type { EquipmentListItemResponse } from '@/api/model'
import { ConfirmActionDialog } from '@/components/ConfirmActionDialog'
import { getErrorMessageForUser } from '@/lib/getErrorMessageForUser'

type CancelOrRestoreEquipmentDialogProps = {
  open: boolean
  /** Cancelled equipment is restored, active equipment is cancelled. */
  equipment: EquipmentListItemResponse
  onClose: () => void
}

export function CancelOrRestoreEquipmentDialog({
  open,
  equipment,
  onClose,
}: CancelOrRestoreEquipmentDialogProps) {
  const queryClient = useQueryClient()
  // Refetch after an error too: after a stale-version 409 the row still has its old version, and
  // trying again gets the same 409. The global handler refetches only after a success.
  const cancelEquipment = useCancelEquipment({
    mutation: { onError: () => queryClient.invalidateQueries() },
  })
  const restoreEquipment = useRestoreEquipment({
    mutation: { onError: () => queryClient.invalidateQueries() },
  })
  const mutation = equipment.isDeleted ? restoreEquipment : cancelEquipment

  async function cancelOrRestoreAndClose() {
    await mutation.mutateAsync({ id: equipment.id, data: { version: equipment.version } })
    onClose()
  }

  return (
    <ConfirmActionDialog
      open={open}
      onClose={onClose}
      onConfirm={cancelOrRestoreAndClose}
      title={`${equipment.isDeleted ? 'Obnovit' : 'Zrušit'} ${equipment.inventoryNumber}?`}
      message={
        equipment.isDeleted
          ? 'Záznam se vrátí do seznamu a bude možné ho znovu upravit.'
          : 'Záznam zmizí ze seznamu. Najdete ho po zapnutí „Zobrazit zrušené“ a můžete ho tam obnovit.'
      }
      confirmLabel={equipment.isDeleted ? 'Obnovit záznam' : 'Zrušit záznam'}
      danger={!equipment.isDeleted}
      isSubmitting={mutation.isPending}
      errorMessage={mutation.error ? getErrorMessageForUser(mutation.error) : null}
    />
  )
}
