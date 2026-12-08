import Close from '@mui/icons-material/Close'
import {
  Dialog as MuiDialog,
  DialogTitle,
  IconButton,
  type DialogProps as MuiDialogProps,
} from '@mui/material'
import type { ReactNode } from 'react'

export type DialogCloseReason = 'closeButton' | 'backdropClick' | 'escapeKeyDown'

type DialogProps = Omit<MuiDialogProps, 'title' | 'onClose'> & {
  title?: ReactNode
  hasCloseButton?: boolean
  closeOnBackdropClick?: boolean
  onClose?: (reason: DialogCloseReason) => void
}

export function Dialog({
  title,
  hasCloseButton = true,
  // A dialog holding a form should not discard the work because the click
  // landed two pixels outside it. Read-only dialogs opt in.
  closeOnBackdropClick = false,
  onClose,
  children,
  ...props
}: DialogProps) {
  return (
    <MuiDialog
      {...props}
      onClose={(_event, reason) => {
        if (reason === 'backdropClick' && !closeOnBackdropClick) return
        onClose?.(reason)
      }}
    >
      {/* Outside the title: inside it, the button's label becomes part of the dialog's name, and a
          screen reader announces "Nový záznam Zavřít". */}
      {title && hasCloseButton && (
        <IconButton
          size="small"
          onClick={() => onClose?.('closeButton')}
          aria-label="Zavřít"
          sx={{ position: 'absolute', top: 16, right: 24 }}
        >
          <Close />
        </IconButton>
      )}
      {title && <DialogTitle sx={hasCloseButton ? { pr: 9 } : undefined}>{title}</DialogTitle>}
      {children}
    </MuiDialog>
  )
}
