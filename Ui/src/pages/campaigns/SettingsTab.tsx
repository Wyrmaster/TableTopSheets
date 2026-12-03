import { Button, Card, Field, Heading, Input, Stack, Text, Textarea } from '@chakra-ui/react'
import { type FormEvent, useState } from 'react'
import { UpdateCampaignIntent } from '@/api'
import { ApiHint } from '@/components/ApiHint'
import { useApiAction } from '@/hooks/useApiAction'
import { useCampaign } from './CampaignContext'
import { DeleteCampaignCard } from './DeleteCampaignCard'
import { InvitesPanel } from './InvitesPanel'

/**
 * Settings of the campaign, for the DM: name and description, invites and (archived only) deleting
 */
export const SettingsTab = () => {
  const {
    campaign,
    readOnly,
    reload,
  } = useCampaign()
  const { run, busy } = useApiAction()
  const [name, setName] = useState(campaign.name)
  const [description, setDescription] = useState(campaign.description)
  const changed = name.trim() !== campaign.name || description !== campaign.description

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const result = await run(new UpdateCampaignIntent(campaign.id, {
      name: name.trim(),
      description,
    }), { success: 'Campaign saved' })
    if (result.ok) {
      reload()
    }
  }

  return (
    <Stack gap='5'>
      <Card.Root>
        <Card.Body>
          <form onSubmit={submit}>
            <Stack gap='4'>
              <Heading size='md'>Campaign</Heading>
              {readOnly && <Text color='fg.muted'>This campaign is archived and can't be changed.</Text>}
              <Field.Root required>
                <Field.Label>Name</Field.Label>
                <Input
                  value={name}
                  onChange={(event) => setName(event.target.value)}
                  disabled={readOnly}
                />
              </Field.Root>
              <Field.Root>
                <Field.Label>Description</Field.Label>
                <Textarea
                  value={description}
                  onChange={(event) => setDescription(event.target.value)}
                  rows={4}
                  disabled={readOnly}
                />
              </Field.Root>
              {!readOnly && (
                <Button
                  type='submit'
                  colorPalette='brand'
                  alignSelf='flex-start'
                  loading={busy}
                  disabled={!name.trim() || !changed}
                >
                  Save
                </Button>
              )}
              <ApiHint>
                <code>PATCH /api/campaigns/{'{id}'}</code>
              </ApiHint>
            </Stack>
          </form>
        </Card.Body>
      </Card.Root>
      <InvitesPanel />
      <DeleteCampaignCard />
    </Stack>
  )
}
