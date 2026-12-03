import { Spinner, Stack, Text } from '@chakra-ui/react'
import { useState } from 'react'
import {
  AddPrivateNoteIntent,
  DeletePrivateNoteIntent,
  EditPrivateNoteIntent,
  ListPrivateNotesIntent,
  type PrivateNoteDto,
  problemMessages,
} from '@/api'
import { ApiHint } from '@/components/ApiHint'
import { useApiAction } from '@/hooks/useApiAction'
import { useIntentQuery } from '@/hooks/useIntentQuery'
import { useCampaign } from './CampaignContext'
import { ConfirmDialog } from '@/components/ConfirmDialog'
import { NoteForm, NoteRow } from './EntryNotes'

/** The private notes of the signed in user in this campaign: nobody else, not even the DM, sees them */
export const PrivateNotesTab = () => {
  const { campaign, readOnly } = useCampaign()
  const key = `private-notes:${campaign.id}:${campaign.status}`
  const notes = useIntentQuery(() => new ListPrivateNotesIntent(campaign.id), key)
  const { run, busy } = useApiAction()
  const [editing, setEditing] = useState<string | null>(null)
  const [deleting, setDeleting] = useState<PrivateNoteDto | null>(null)

  const add = async (text: string) => {
    const result = await run(new AddPrivateNoteIntent(campaign.id, { text }))
    if (result.ok) {
      notes.reload()
    }

    return result.ok
  }

  const edit = async (note: PrivateNoteDto, text: string) => {
    const result = await run(new EditPrivateNoteIntent(campaign.id, note.id, { text }))
    if (result.ok) {
      setEditing(null)
      notes.reload()
    }

    return result.ok
  }

  const remove = async () => {
    if (!deleting) {
      return
    }

    const result = await run(new DeletePrivateNoteIntent(campaign.id, deleting.id), { success: 'Note deleted' })
    if (result.ok) {
      setDeleting(null)
      notes.reload()
    }
  }

  return (
    <Stack gap='4'>
      <Text color='fg.muted'>Only you can see these notes.</Text>
      {!readOnly && (
        <NoteForm
          placeholder='Write a private note'
          submitLabel='Add note'
          busy={busy}
          onSubmit={add}
        />
      )}
      {notes.problem && <Text color='fg.error'>{problemMessages(notes.problem).join(' ')}</Text>}
      {notes.loading && !notes.data && <Spinner />}
      {notes.data?.length === 0 && <Text color='fg.muted'>No notes yet.</Text>}
      {notes.data?.map((note) => editing === note.id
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
            time={note.updatedAt}
            text={note.text}
            canEdit={!readOnly}
            canDelete={!readOnly}
            onEdit={() => setEditing(note.id)}
            onDelete={() => setDeleting(note)}
          />
        ))}
      {deleting && (
        <ConfirmDialog
          title='Delete note?'
          confirmLabel='Delete'
          busy={busy}
          onConfirm={remove}
          onCancel={() => setDeleting(null)}
        >
          The note is deleted.
        </ConfirmDialog>
      )}
      <ApiHint>
        <code>GET, POST /api/campaigns/{'{id}'}/private-notes</code>,{' '}
        <code>PATCH, DELETE …/private-notes/{'{noteId}'}</code>
      </ApiHint>
    </Stack>
  )
}
