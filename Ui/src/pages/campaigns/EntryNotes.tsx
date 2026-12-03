import { Box, Button, Flex, HStack, Stack, Text, Textarea } from '@chakra-ui/react'
import { type FormEvent, useState } from 'react'
import {
  AddEntryNoteIntent,
  DeleteEntryNoteIntent,
  EditEntryNoteIntent,
  type EntryNoteDto,
  type StoryEntryDto,
} from '@/api'
import { Icon } from '@/components/Icon'
import { deleteIcon, editIcon } from '@/components/icons'
import { useApiAction } from '@/hooks/useApiAction'
import { useCampaign } from './CampaignContext'
import { ConfirmDialog } from '@/components/ConfirmDialog'

interface NoteFormProps {
  initial?: string
  placeholder: string
  submitLabel: string
  busy: boolean
  /** Save the text; resolves true when it was saved (the form then clears) */
  onSubmit: (text: string) => Promise<boolean>
  onCancel?: () => void
}

/** Textarea with a submit button, for adding and editing notes */
export const NoteForm = ({
  initial = '',
  placeholder,
  submitLabel,
  busy,
  onSubmit,
  onCancel,
}: NoteFormProps) => {
  const [text, setText] = useState(initial)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (await onSubmit(text.trim())) {
      setText(initial)
    }
  }

  return (
    <form onSubmit={submit}>
      <Stack gap='2'>
        <Textarea
          value={text}
          onChange={(event) => setText(event.target.value)}
          placeholder={placeholder}
          rows={3}
        />
        <HStack justify='flex-end'>
          {onCancel && (
            <Button
              size='sm'
              variant='outline'
              onClick={onCancel}
            >
              Cancel
            </Button>
          )}
          <Button
            type='submit'
            size='sm'
            colorPalette='brand'
            loading={busy}
            disabled={!text.trim()}
          >
            {submitLabel}
          </Button>
        </HStack>
      </Stack>
    </form>
  )
}

interface NoteRowProps {
  author?: string
  /** ISO time of the note */
  time: string
  text: string
  canEdit: boolean
  canDelete: boolean
  onEdit: () => void
  onDelete: () => void
}

/** A note with author, time and (optional) edit and delete buttons */
export const NoteRow = ({
  author,
  time,
  text,
  canEdit,
  canDelete,
  onEdit,
  onDelete,
}: NoteRowProps) => (
  <Box
    px='3'
    py='2'
    bg='bg.subtle'
    rounded='md'
  >
    <Flex
      gap='2'
      align='center'
      justify='space-between'
    >
      <Text
        fontSize='xs'
        color='fg.muted'
        minW='0'
      >
        {author && <b>{author} · </b>}
        {new Date(time).toLocaleString(undefined, {
          dateStyle: 'medium',
          timeStyle: 'short',
        })}
      </Text>
      <HStack gap='0'>
        {canEdit && (
          <Button
            size='xs'
            variant='ghost'
            aria-label='Edit note'
            onClick={onEdit}
          >
            <Icon path={editIcon} />
          </Button>
        )}
        {canDelete && (
          <Button
            size='xs'
            variant='ghost'
            colorPalette='red'
            aria-label='Delete note'
            onClick={onDelete}
          >
            <Icon path={deleteIcon} />
          </Button>
        )}
      </HStack>
    </Flex>
    <Text
      whiteSpace='pre-wrap'
      wordBreak='break-word'
    >
      {text}
    </Text>
  </Box>
)

interface EntryNotesProps {
  entry: StoryEntryDto
  /** A note was added, changed or deleted */
  onChanged: () => void
}

/**
 * The notes of a story entry. Every member can add notes while the campaign isn't archived, edit their own and delete
 * their own; the DM can delete any note.
 */
export const EntryNotes = ({ entry, onChanged }: EntryNotesProps) => {
  const {
    campaign,
    isDm,
    readOnly,
    userId,
  } = useCampaign()
  const { run, busy } = useApiAction()
  const [editing, setEditing] = useState<string | null>(null)
  const [deleting, setDeleting] = useState<EntryNoteDto | null>(null)

  const add = async (text: string) => {
    const result = await run(new AddEntryNoteIntent(campaign.id, entry.id, { text }))
    if (result.ok) {
      onChanged()
    }

    return result.ok
  }

  const edit = async (note: EntryNoteDto, text: string) => {
    const result = await run(new EditEntryNoteIntent(campaign.id, note.id, { text }))
    if (result.ok) {
      setEditing(null)
      onChanged()
    }

    return result.ok
  }

  const remove = async () => {
    if (!deleting) {
      return
    }

    const result = await run(new DeleteEntryNoteIntent(campaign.id, deleting.id), { success: 'Note deleted' })
    if (result.ok) {
      setDeleting(null)
      onChanged()
    }
  }

  return (
    <Stack gap='2'>
      {entry.notes.length > 0 && (
        <Text
          fontSize='sm'
          fontWeight='semibold'
        >
          Notes ({entry.notes.length})
        </Text>
      )}
      {entry.notes.map((note) => {
        const own = !readOnly && note.authorId === userId
        return editing === note.id
          ? (
            <NoteForm
              key={note.id}
              initial={note.text}
              placeholder='Note'
              submitLabel='Save'
              busy={busy}
              onSubmit={(text) => edit(note, text)}
              onCancel={() => setEditing(null)}
            />
          )
          : (
            <NoteRow
              key={note.id}
              author={note.authorName}
              time={note.createdAt}
              text={note.text}
              canEdit={own}
              canDelete={own || (isDm && !readOnly)}
              onEdit={() => setEditing(note.id)}
              onDelete={() => setDeleting(note)}
            />
          )
      })}
      {!readOnly && (
        <NoteForm
          placeholder='Add a note'
          submitLabel='Add note'
          busy={busy}
          onSubmit={add}
        />
      )}
      {deleting && (
        <ConfirmDialog
          title='Delete note?'
          confirmLabel='Delete'
          busy={busy}
          onConfirm={remove}
          onCancel={() => setDeleting(null)}
        >
          The note by {deleting.authorName} is deleted for everyone.
        </ConfirmDialog>
      )}
    </Stack>
  )
}
