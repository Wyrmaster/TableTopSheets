import { Button, Card, Dialog, Field, Heading, Input, Portal, Stack, Text } from '@chakra-ui/react'
import { type FormEvent, useState } from 'react'
import { useNavigate } from 'react-router'
import { DeleteCampaignIntent } from '@/api'
import { ApiHint } from '@/components/ApiHint'
import { useApiAction } from '@/hooks/useApiAction'
import { useCampaign } from './CampaignContext'

/**
 * Deleting an archived campaign for good; the name has to be typed to enable the button
 */
export const DeleteCampaignCard = () => {
  const { campaign, isDm } = useCampaign()
  const { run, busy } = useApiAction()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const [typed, setTyped] = useState('')

  if (!isDm || campaign.status !== 'Archived') {
    return null
  }

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const result = await run(new DeleteCampaignIntent(campaign.id), { success: 'Campaign deleted' })
    if (result.ok) {
      setOpen(false)
      navigate('/campaigns')
    }
  }

  return (
    <Card.Root borderColor='red.muted'>
      <Card.Body>
        <Stack gap='3'>
          <Heading size='md'>Delete campaign</Heading>
          <Text color='fg.muted'>
            Deleting is permanent: the story, notes and invites are gone for everyone. Characters stay.
          </Text>
          <Dialog.Root
            placement='center'
            open={open}
            onOpenChange={(details) => {
              setOpen(details.open)
              setTyped('')
            }}
          >
            <Dialog.Trigger asChild>
              <Button
                colorPalette='red'
                alignSelf='flex-start'
              >
                Delete campaign
              </Button>
            </Dialog.Trigger>
            <Portal>
              <Dialog.Backdrop />
              <Dialog.Positioner>
                <Dialog.Content>
                  <form onSubmit={submit}>
                    <Dialog.Header>
                      <Dialog.Title>Delete campaign</Dialog.Title>
                    </Dialog.Header>
                    <Dialog.Body>
                      <Stack gap='4'>
                        <Text wordBreak='break-word'>
                          This can't be undone. Type <b>{campaign.name}</b> to confirm.
                        </Text>
                        <Field.Root>
                          <Field.Label>Campaign name</Field.Label>
                          <Input
                            value={typed}
                            onChange={(event) => setTyped(event.target.value)}
                            autoFocus
                          />
                        </Field.Root>
                      </Stack>
                    </Dialog.Body>
                    <Dialog.Footer>
                      <Dialog.ActionTrigger asChild>
                        <Button variant='outline'>Cancel</Button>
                      </Dialog.ActionTrigger>
                      <Button
                        type='submit'
                        colorPalette='red'
                        loading={busy}
                        disabled={typed !== campaign.name}
                      >
                        Delete
                      </Button>
                    </Dialog.Footer>
                  </form>
                </Dialog.Content>
              </Dialog.Positioner>
            </Portal>
          </Dialog.Root>
          <ApiHint>
            <code>DELETE /api/campaigns/{'{id}'}</code>
          </ApiHint>
        </Stack>
      </Card.Body>
    </Card.Root>
  )
}
