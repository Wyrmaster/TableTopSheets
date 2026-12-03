import { Button, Checkbox, Dialog, Field, Input, Portal, Stack, Textarea } from '@chakra-ui/react'
import { type FormEvent, useState } from 'react'
import { CreateStoryEntryIntent, type StoryEntryDto, UpdateStoryEntryIntent } from '@/api'
import { useApiAction } from '@/hooks/useApiAction'
import { today } from './campaigns'
import { useCampaign } from './CampaignContext'

interface EntryEditorProps {
  /** Entry to change; undefined creates a new one */
  entry?: StoryEntryDto
  onClose: () => void
  /** The entry was saved */
  onSaved: () => void
}

/**
 * Dialog (full screen on phones) to write or change a story entry: date, title, text and the DM-only mark.
 * Mount it only while it is open, so every opening starts from the entry.
 */
export const EntryEditor = ({
  entry,
  onClose,
  onSaved,
}: EntryEditorProps) => {
  const { campaign } = useCampaign()
  const { run, busy } = useApiAction()
  const [date, setDate] = useState(entry?.date ?? today())
  const [title, setTitle] = useState(entry?.title ?? '')
  const [text, setText] = useState(entry?.text ?? '')
  const [dmOnly, setDmOnly] = useState(entry?.dmOnly ?? false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const body = {
      title: title.trim(),
      text,
      date: date || null,
      dmOnly,
    }
    const intent = entry
      ? new UpdateStoryEntryIntent(campaign.id, entry.id, body)
      : new CreateStoryEntryIntent(campaign.id, body)
    const result = await run(intent, { success: entry ? 'Entry saved' : 'Entry added' })
    if (result.ok) {
      onSaved()
    }
  }

  return (
    <Dialog.Root
      open
      placement='center'
      size={{
        base: 'full',
        md: 'lg',
      }}
      onOpenChange={(details) => !details.open && onClose()}
    >
      <Portal>
        <Dialog.Backdrop />
        <Dialog.Positioner>
          <Dialog.Content>
            <form onSubmit={submit}>
              <Dialog.Header>
                <Dialog.Title>{entry ? 'Edit entry' : 'New entry'}</Dialog.Title>
              </Dialog.Header>
              <Dialog.Body>
                <Stack gap='4'>
                  <Field.Root required>
                    <Field.Label>Date</Field.Label>
                    <Input
                      type='date'
                      value={date}
                      onChange={(event) => setDate(event.target.value)}
                    />
                  </Field.Root>
                  <Field.Root required>
                    <Field.Label>Title</Field.Label>
                    <Input
                      value={title}
                      onChange={(event) => setTitle(event.target.value)}
                      autoFocus
                    />
                  </Field.Root>
                  <Field.Root>
                    <Field.Label>Text</Field.Label>
                    <Textarea
                      value={text}
                      onChange={(event) => setText(event.target.value)}
                      rows={10}
                    />
                  </Field.Root>
                  <Checkbox.Root
                    checked={dmOnly}
                    onCheckedChange={(details) => setDmOnly(details.checked === true)}
                  >
                    <Checkbox.HiddenInput />
                    <Checkbox.Control />
                    <Checkbox.Label>DM only (players don't see this entry)</Checkbox.Label>
                  </Checkbox.Root>
                </Stack>
              </Dialog.Body>
              <Dialog.Footer>
                <Dialog.ActionTrigger asChild>
                  <Button variant='outline'>Cancel</Button>
                </Dialog.ActionTrigger>
                <Button
                  type='submit'
                  colorPalette='brand'
                  loading={busy}
                  disabled={!title.trim()}
                >
                  Save
                </Button>
              </Dialog.Footer>
            </form>
          </Dialog.Content>
        </Dialog.Positioner>
      </Portal>
    </Dialog.Root>
  )
}
