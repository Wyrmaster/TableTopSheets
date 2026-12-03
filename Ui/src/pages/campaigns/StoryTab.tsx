import { Button, Flex, Spinner, Stack, Text } from '@chakra-ui/react'
import { useState } from 'react'
import { DeleteStoryEntryIntent, ListStoryEntriesIntent, problemMessages, type StoryEntryDto } from '@/api'
import { ApiHint } from '@/components/ApiHint'
import { Icon } from '@/components/Icon'
import { plusIcon } from '@/components/icons'
import { useApiAction } from '@/hooks/useApiAction'
import { useIntentQuery } from '@/hooks/useIntentQuery'
import { useCampaign } from './CampaignContext'
import { ConfirmDialog } from '@/components/ConfirmDialog'
import { EntryEditor } from './EntryEditor'
import { StoryEntryCard } from './StoryEntryCard'

/** The story of the campaign, newest entry first, with notes; the DM writes, changes and deletes entries */
export const StoryTab = () => {
  const {
    campaign,
    isDm,
    readOnly,
  } = useCampaign()
  const key = `entries:${campaign.id}:${campaign.status}`
  const entries = useIntentQuery(() => new ListStoryEntriesIntent(campaign.id), key)
  const { run, busy } = useApiAction()
  // 'new' opens the editor empty, an entry opens it for that entry
  const [editing, setEditing] = useState<StoryEntryDto | 'new' | null>(null)
  const [deleting, setDeleting] = useState<StoryEntryDto | null>(null)
  const manage = isDm && !readOnly

  const saved = () => {
    setEditing(null)
    entries.reload()
  }

  const remove = async () => {
    if (!deleting) {
      return
    }

    const result = await run(new DeleteStoryEntryIntent(campaign.id, deleting.id), { success: 'Entry deleted' })
    if (result.ok) {
      setDeleting(null)
      entries.reload()
    }
  }

  return (
    <Stack gap='4'>
      {manage && (
        <Flex justify='flex-end'>
          <Button
            colorPalette='brand'
            onClick={() => setEditing('new')}
          >
            <Icon path={plusIcon} />
            New entry
          </Button>
        </Flex>
      )}
      {entries.problem && <Text color='fg.error'>{problemMessages(entries.problem).join(' ')}</Text>}
      {entries.loading && !entries.data && <Spinner />}
      {entries.data?.length === 0 && <Text color='fg.muted'>No story entries yet.</Text>}
      {entries.data?.map((entry) => (
        <StoryEntryCard
          key={entry.id}
          entry={entry}
          manage={manage}
          onEdit={setEditing}
          onDelete={setDeleting}
          onChanged={entries.reload}
        />
      ))}
      {editing && (
        <EntryEditor
          entry={editing === 'new' ? undefined : editing}
          onClose={() => setEditing(null)}
          onSaved={saved}
        />
      )}
      {deleting && (
        <ConfirmDialog
          title='Delete entry?'
          confirmLabel='Delete'
          busy={busy}
          onConfirm={remove}
          onCancel={() => setDeleting(null)}
        >
          "{deleting.title}" is deleted with all its notes.
        </ConfirmDialog>
      )}
      <ApiHint>
        <code>GET /api/campaigns/{'{id}'}/entries</code>, <code>POST …/entries</code>,{' '}
        <code>PATCH, DELETE …/entries/{'{entryId}'}</code>,{' '}
        <code>POST …/entries/{'{entryId}'}/notes</code>, <code>PATCH, DELETE …/notes/{'{noteId}'}</code>
      </ApiHint>
    </Stack>
  )
}
