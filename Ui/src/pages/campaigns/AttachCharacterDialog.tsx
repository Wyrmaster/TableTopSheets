import { Button, Dialog, Portal, Spinner, Stack, Text } from '@chakra-ui/react'
import { useState } from 'react'
import { AttachCharacterIntent, ListCharactersIntent, problemMessages } from '@/api'
import { useApiAction } from '@/hooks/useApiAction'
import { useIntentQuery } from '@/hooks/useIntentQuery'
import { isPlayable } from './campaigns'
import { characterClasses } from './characterClasses'

export interface AttachCharacterDialogProps {
  campaignId: string
  /** ids of the characters that are already in the campaign */
  attachedIds: string[]
  onAttached: () => void
}

/**
 * Button and dialog to bring one of the user's own characters into the campaign
 */
export const AttachCharacterDialog = ({
  campaignId,
  attachedIds,
  onAttached,
}: AttachCharacterDialogProps) => {
  const [open, setOpen] = useState(false)
  const { run, busy } = useApiAction()
  const characters = useIntentQuery(
    () => (open ? new ListCharactersIntent({
      sort: 'name',
      pageSize: 100,
    }) : null),
    String(open),
  )
  const available = characters.data?.items
    .filter((character) => isPlayable(character) && !attachedIds.includes(character.id)) ?? []

  const attach = async (characterId: string, name: string) => {
    const result = await run(new AttachCharacterIntent(campaignId, characterId), { success: `${name} added` })
    if (result.ok) {
      setOpen(false)
      onAttached()
    }
  }

  return (
    <Dialog.Root
      placement='center'
      open={open}
      onOpenChange={(details) => setOpen(details.open)}
    >
      <Dialog.Trigger asChild>
        <Button
          size='sm'
          variant='outline'
        >
          Add character
        </Button>
      </Dialog.Trigger>
      <Portal>
        <Dialog.Backdrop />
        <Dialog.Positioner>
          <Dialog.Content>
            <Dialog.Header>
              <Dialog.Title>Add a character</Dialog.Title>
            </Dialog.Header>
            <Dialog.Body>
              <Stack gap='2'>
                {characters.loading && !characters.data && <Spinner />}
                {characters.problem && <Text color='fg.error'>{problemMessages(characters.problem).join(' ')}</Text>}
                {characters.data && available.length === 0 && (
                  <Text color='fg.muted'>You have no character left to add.</Text>
                )}
                {available.map((character) => (
                  <Button
                    key={character.id}
                    variant='outline'
                    justifyContent='space-between'
                    h='auto'
                    py='2'
                    whiteSpace='normal'
                    textAlign='start'
                    disabled={busy}
                    onClick={() => attach(character.id, character.name)}
                  >
                    <span>{character.name}</span>
                    <Text
                      as='span'
                      fontSize='sm'
                      color='fg.muted'
                    >
                      {characterClasses(character.classes.map((entry) => ({
                        className: entry.name,
                        level: entry.level,
                      }))) || 'no class yet'}
                    </Text>
                  </Button>
                ))}
              </Stack>
            </Dialog.Body>
            <Dialog.Footer>
              <Dialog.ActionTrigger asChild>
                <Button variant='outline'>Cancel</Button>
              </Dialog.ActionTrigger>
            </Dialog.Footer>
          </Dialog.Content>
        </Dialog.Positioner>
      </Portal>
    </Dialog.Root>
  )
}
