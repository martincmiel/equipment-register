import { Add } from '@mui/icons-material'
import { Button } from '@mui/material'
import { useState } from 'react'

import { EquipmentFormDialog } from '@/features/equipment/components/EquipmentFormDialog'
import { useDialogState } from '@/hooks/useDialogState'

export function CreateEquipmentButton() {
  const formDialog = useDialogState()
  // A new key per open remounts the form. Without it, the values from the last time (saved, or
  // discarded on close) are still filled in.
  const [formDialogKey, setFormDialogKey] = useState(0)

  function openFormDialog() {
    setFormDialogKey((key) => key + 1)
    formDialog.open()
  }

  return (
    <>
      <Button variant="contained" startIcon={<Add />} onClick={openFormDialog}>
        Nový záznam
      </Button>
      <EquipmentFormDialog
        key={formDialogKey}
        open={formDialog.isOpen}
        equipmentId={null}
        onClose={formDialog.close}
      />
    </>
  )
}
