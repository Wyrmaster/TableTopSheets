import { Button, Text } from '@chakra-ui/react'
import { type ReactNode, useState } from 'react'
import { ConfirmDialog } from '@/components/ConfirmDialog'

export interface ConfirmButtonProps {
  label: string
  title: string
  children: ReactNode
  confirmLabel?: string
  colorPalette?: string
  variant?: 'solid' | 'outline' | 'ghost'
  onConfirm: () => Promise<boolean>
}

/**
 * A button that asks for a confirmation first; the dialog closes when `onConfirm` answers true
 */
export const ConfirmButton = ({
  label,
  title,
  children,
  confirmLabel,
  colorPalette,
  variant = 'outline',
  onConfirm,
}: ConfirmButtonProps) => {
  const [open, setOpen] = useState(false)
  const [busy, setBusy] = useState(false)

  const confirm = async () => {
    setBusy(true)
    try {
      if (await onConfirm()) {
        setOpen(false)
      }
    }
    finally {
      setBusy(false)
    }
  }

  return (
    <>
      <Button
        size='sm'
        variant={variant}
        colorPalette={colorPalette}
        onClick={() => setOpen(true)}
      >
        {label}
      </Button>
      {open && (
        <ConfirmDialog
          title={title}
          confirmLabel={confirmLabel ?? label}
          colorPalette={colorPalette}
          busy={busy}
          onConfirm={confirm}
          onCancel={() => setOpen(false)}
        >
          <Text color='fg.muted'>{children}</Text>
        </ConfirmDialog>
      )}
    </>
  )
}
