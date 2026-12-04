import { Button, DialogActions, DialogContent, DialogContentText } from '@mui/material'
import type { ReactNode } from 'react'

import { Dialog } from './Dialog'

type ConfirmActionDialogProps = {
  open: boolean
  onClose: () => void
  onConfirm: () => unknown | Promise<unknown>
  title: string
  message: ReactNode
  confirmLabel?: string
  isSubmitting?: boolean
  danger?: boolean
}

export function ConfirmActionDialog({
  open,
  onClose,
  onConfirm,
  title,
  message,
  confirmLabel = 'Potvrdit',
  isSubmitting = false,
  danger = true,
}: ConfirmActionDialogProps) {
  return (
    <Dialog
      open={open}
      // MUI 9 has no disableEscapeKeyDown, so Escape arrives here like any other close, and
      // disabling the Zpět button doesn't stop it. Without this check the dialog closes while the
      // action is still running.
      onClose={() => {
        if (!isSubmitting) onClose()
      }}
      title={title}
      hasCloseButton={false}
      maxWidth="xs"
      fullWidth
    >
      <DialogContent>
        <DialogContentText>{message}</DialogContentText>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={isSubmitting}>
          Zpět
        </Button>
        <Button
          variant="contained"
          color={danger ? 'error' : 'primary'}
          loading={isSubmitting}
          onClick={() => {
            // Caught only so a failed action isn't also an unhandled rejection. Showing the error
            // is the caller's job, from its own mutation.
            void Promise.resolve(onConfirm()).catch(() => {})
          }}
        >
          {confirmLabel}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
