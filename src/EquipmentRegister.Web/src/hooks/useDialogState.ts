import { useState } from 'react'

export function useDialogState(initial = false) {
  const [isOpen, setIsOpen] = useState(initial)
  const [hasOpened, setHasOpened] = useState(initial)

  return {
    isOpen,
    // Render the dialog from its first open on, not only while isOpen: unmounting it on close cuts
    // MUI's closing animation.
    hasOpened,
    open: () => {
      setIsOpen(true)
      setHasOpened(true)
    },
    close: () => setIsOpen(false),
  }
}

// `subject` stays set after close, so the dialog's text doesn't go blank during MUI's closing
// animation. The next open replaces it.
export function useDialogWith<T>() {
  const [subject, setSubject] = useState<T | null>(null)
  const [isOpen, setIsOpen] = useState(false)
  const [hasOpened, setHasOpened] = useState(false)

  return {
    isOpen,
    subject,
    // As in useDialogState.
    hasOpened,
    open: (next: T) => {
      setSubject(next)
      setIsOpen(true)
      setHasOpened(true)
    },
    close: () => setIsOpen(false),
  }
}
