import { Button, Dialog, Portal } from '@chakra-ui/react'
import type { ReactNode } from 'react'

export interface ConfirmDialogProps {
  title: string
  children: ReactNode
  confirmLabel: string
  busy?: boolean
  colorPalette?: string
  onConfirm: () => void
  onCancel: () => void
}

/**
 * Confirmation before something destructive happens; mount it only while it is open
 */
export const ConfirmDialog = ({
  title,
  children,
  confirmLabel,
  busy,
  colorPalette = 'red',
  onConfirm,
  onCancel,
}: ConfirmDialogProps) => (
  <Dialog.Root
    open
    role='alertdialog'
    placement='center'
    onOpenChange={(details) => !details.open && onCancel()}
  >
    <Portal>
      <Dialog.Backdrop />
      <Dialog.Positioner>
        <Dialog.Content>
          <Dialog.Header>
            <Dialog.Title>{title}</Dialog.Title>
          </Dialog.Header>
          <Dialog.Body>{children}</Dialog.Body>
          <Dialog.Footer>
            <Button
              variant='outline'
              onClick={onCancel}
            >
              Cancel
            </Button>
            <Button
              colorPalette={colorPalette}
              loading={busy}
              onClick={onConfirm}
            >
              {confirmLabel}
            </Button>
          </Dialog.Footer>
        </Dialog.Content>
      </Dialog.Positioner>
    </Portal>
  </Dialog.Root>
)
