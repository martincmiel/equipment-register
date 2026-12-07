import { Alert, Button, DialogActions, DialogContent, DialogContentText, Stack } from '@mui/material'
import { useEffect, useId, useRef, type ReactNode } from 'react'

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
  errorMessage?: string | null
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
  errorMessage = null,
}: ConfirmActionDialogProps) {
  const messageId = useId()
  const backOrCloseButtonRef = useRef<HTMLButtonElement>(null)
  // The error replaces the focused confirm button. Without this, focus drops to the dialog itself.
  useEffect(() => {
    if (errorMessage !== null) backOrCloseButtonRef.current?.focus()
  }, [errorMessage])

  return (
    <Dialog
      open={open}
      role="alertdialog"
      aria-describedby={messageId}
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
        <Stack spacing={2}>
          {errorMessage !== null && <Alert severity="error">{errorMessage}</Alert>}
          <DialogContentText id={messageId}>{message}</DialogContentText>
        </Stack>
      </DialogContent>
      <DialogActions>
        {/* Focus starts on the safe button, so an Enter pressed right after opening doesn't cancel
            the record or discard the changes. */}
        <Button ref={backOrCloseButtonRef} autoFocus onClick={onClose} disabled={isSubmitting}>
          {errorMessage !== null ? 'Zavřít' : 'Zpět'}
        </Button>
        {errorMessage === null && (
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
        )}
      </DialogActions>
    </Dialog>
  )
}
