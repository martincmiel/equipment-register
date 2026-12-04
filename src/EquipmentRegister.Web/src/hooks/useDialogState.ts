import { useState } from 'react'

/**
 * A dialog opened from one component, that dies with it. This is the default —
 * a dialog only belongs in global state once something outside the page opens
 * it, or it has to outlive whatever opened it.
 */
export function useDialogState(initial = false) {
  const [isOpen, setIsOpen] = useState(initial)
  const [hasOpened, setHasOpened] = useState(initial)

  return {
    isOpen,
    /**
     * For a lazily-loaded dialog: render it from the first open and leave it
     * rendered. Rendering unconditionally downloads its chunk on page load and
     * defeats the split; unmounting on close cuts MUI's exit animation.
     */
    hasOpened,
    open: () => {
      setIsOpen(true)
      setHasOpened(true)
    },
    close: () => setIsOpen(false),
  }
}

/**
 * The table-row case, where the payload is "which row".
 *
 * `subject` is kept on close rather than nulled, so the name does not vanish
 * mid-exit-animation. It is replaced on the next open.
 */
export function useDialogWith<T>() {
  const [subject, setSubject] = useState<T | null>(null)
  const [isOpen, setIsOpen] = useState(false)
  const [hasOpened, setHasOpened] = useState(false)

  return {
    isOpen,
    subject,
    /** As above: mount a lazily-loaded dialog from its first open, and leave it. */
    hasOpened,
    open: (next: T) => {
      setSubject(next)
      setIsOpen(true)
      setHasOpened(true)
    },
    close: () => setIsOpen(false),
  }
}
