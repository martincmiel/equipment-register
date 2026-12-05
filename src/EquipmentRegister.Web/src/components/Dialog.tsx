import { Close } from '@mui/icons-material'
import {
  Dialog as MuiDialog,
  DialogTitle,
  IconButton,
  type DialogProps as MuiDialogProps,
} from '@mui/material'
import type { ReactNode } from 'react'

/**
 * MUI's own reason union has no member for "the user clicked our close button",
 * only backdropClick and escapeKeyDown. Passing one of those from the button
 * would be a lie a caller cannot see through — a dialog that wants to confirm
 * before discarding on Escape but close at once on the X could not tell them
 * apart.
 */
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
      {/* Outside the title: inside it, the button's label became part of the dialog's name, and a
          screen reader announced "Nový záznam Zavřít". */}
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
