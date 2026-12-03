import {
  Badge,
  Box,
  Button,
  Card,
  Dialog,
  Field,
  Flex,
  Heading,
  HStack,
  Input,
  Portal,
  SimpleGrid,
  Spinner,
  Stack,
  Table,
  Text,
  Textarea,
} from '@chakra-ui/react'
import { type FormEvent, useState } from 'react'
import { useNavigate } from 'react-router'
import { type CampaignSummaryDto, CreateCampaignIntent, ListCampaignsIntent, problemMessages } from '@/api'
import { ApiHint } from '@/components/ApiHint'
import { Icon } from '@/components/Icon'
import { plusIcon } from '@/components/icons'
import { useApiAction } from '@/hooks/useApiAction'
import { useIntentQuery } from '@/hooks/useIntentQuery'
import { campaignRoute, roleLabel, statusLabel, statusPalette } from './campaigns'

/**
 * The campaigns the signed in user runs as DM or plays in: cards on phones, a table on desktop, and a dialog to create
 * a campaign
 */
export const CampaignsPage = () => {
  const campaigns = useIntentQuery(() => new ListCampaignsIntent(), 'campaigns')
  const navigate = useNavigate()
  const open = (campaign: CampaignSummaryDto) => navigate(campaignRoute(campaign.id))

  return (
    <Stack
      gap='5'
      px={{
        base: '4',
        md: '6',
      }}
      py={{
        base: '5',
        md: '7',
      }}
    >
      <Flex
        wrap='wrap'
        gap='3'
        align='center'
        justify='space-between'
      >
        <Box>
          <Heading size='2xl'>Campaigns</Heading>
          <Text color='fg.muted'>
            {campaigns.data ? `${campaigns.data.length} campaigns · the ones you run and the ones you play in` : ' '}
          </Text>
        </Box>
        <CreateCampaignDialog onCreated={(id) => navigate(campaignRoute(id))} />
      </Flex>

      {campaigns.problem && <Text color='fg.error'>{problemMessages(campaigns.problem).join(' ')}</Text>}
      {campaigns.loading && !campaigns.data && <Spinner />}
      {campaigns.data?.length === 0 && (
        <Text color='fg.muted'>No campaigns yet – create one, or open the invite link of your DM.</Text>
      )}

      {campaigns.data && campaigns.data.length > 0 && (
        <>
          <SimpleGrid
            hideFrom='md'
            columns={1}
            gap='3'
          >
            {campaigns.data.map((campaign) => (
              <CampaignCard
                key={campaign.id}
                campaign={campaign}
                onOpen={open}
              />
            ))}
          </SimpleGrid>
          <Box hideBelow='md'>
            <CampaignTable
              campaigns={campaigns.data}
              onOpen={open}
            />
          </Box>
        </>
      )}
      <ApiHint>
        <code>GET /api/campaigns</code>, <code>POST /api/campaigns</code>
      </ApiHint>
    </Stack>
  )
}

const Badges = ({ campaign }: { campaign: CampaignSummaryDto }) => (
  <HStack
    gap='2'
    wrap='wrap'
  >
    <Badge colorPalette={statusPalette(campaign.status)}>{statusLabel(campaign.status)}</Badge>
    <Badge variant='outline'>{roleLabel(campaign.role)}</Badge>
    {campaign.handoverOffered && <Badge colorPalette='purple'>DM role offered to you</Badge>}
  </HStack>
)

interface RowProps {
  campaign: CampaignSummaryDto
  onOpen: (campaign: CampaignSummaryDto) => void
}

const CampaignCard = ({ campaign, onOpen }: RowProps) => (
  <Card.Root
    cursor='pointer'
    _hover={{ borderColor: 'brand.solid' }}
    onClick={() => onOpen(campaign)}
  >
    <Card.Body gap='2'>
      <Heading
        size='md'
        wordBreak='break-word'
      >
        {campaign.name}
      </Heading>
      <Text
        fontSize='sm'
        color='fg.muted'
      >
        DM {campaign.dmName} · {campaign.playerCount} players
      </Text>
      <Badges campaign={campaign} />
    </Card.Body>
  </Card.Root>
)

const CampaignTable = ({ campaigns, onOpen }: Pick<RowProps, 'onOpen'> & { campaigns: CampaignSummaryDto[] }) => (
  <Table.Root interactive>
    <Table.Header>
      <Table.Row>
        <Table.ColumnHeader>Name</Table.ColumnHeader>
        <Table.ColumnHeader>DM</Table.ColumnHeader>
        <Table.ColumnHeader>Players</Table.ColumnHeader>
        <Table.ColumnHeader>Status</Table.ColumnHeader>
      </Table.Row>
    </Table.Header>
    <Table.Body>
      {campaigns.map((campaign) => (
        <Table.Row
          key={campaign.id}
          cursor='pointer'
          onClick={() => onOpen(campaign)}
        >
          <Table.Cell fontWeight='semibold'>{campaign.name}</Table.Cell>
          <Table.Cell>{campaign.dmName}</Table.Cell>
          <Table.Cell>{campaign.playerCount}</Table.Cell>
          <Table.Cell>
            <Badges campaign={campaign} />
          </Table.Cell>
        </Table.Row>
      ))}
    </Table.Body>
  </Table.Root>
)

/**
 * Name (required) and description of a new campaign; the creator becomes its DM
 */
const CreateCampaignDialog = ({ onCreated }: { onCreated: (id: string) => void }) => {
  const { run, busy } = useApiAction()
  const [open, setOpen] = useState(false)
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const result = await run(new CreateCampaignIntent({
      name,
      description: description || null,
    }), { success: 'Campaign created' })
    if (result.ok) {
      setOpen(false)
      setName('')
      setDescription('')
      onCreated(result.data.id)
    }
  }

  return (
    <Dialog.Root
      placement='center'
      open={open}
      onOpenChange={(details) => setOpen(details.open)}
    >
      <Dialog.Trigger asChild>
        <Button colorPalette='brand'>
          <Icon path={plusIcon} />
          New campaign
        </Button>
      </Dialog.Trigger>
      <Portal>
        <Dialog.Backdrop />
        <Dialog.Positioner>
          <Dialog.Content>
            <form onSubmit={submit}>
              <Dialog.Header>
                <Dialog.Title>New campaign</Dialog.Title>
              </Dialog.Header>
              <Dialog.Body>
                <Stack gap='4'>
                  <Field.Root required>
                    <Field.Label>Name</Field.Label>
                    <Input
                      value={name}
                      onChange={(event) => setName(event.target.value)}
                      autoFocus
                    />
                  </Field.Root>
                  <Field.Root>
                    <Field.Label>Description</Field.Label>
                    <Textarea
                      value={description}
                      onChange={(event) => setDescription(event.target.value)}
                      rows={4}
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
                  colorPalette='brand'
                  loading={busy}
                  disabled={!name.trim()}
                >
                  Create
                </Button>
              </Dialog.Footer>
            </form>
          </Dialog.Content>
        </Dialog.Positioner>
      </Portal>
    </Dialog.Root>
  )
}
