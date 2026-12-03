import { Badge, Box, Button, Card, Code, Flex, Heading, HStack, Spinner, Stack, Text } from '@chakra-ui/react'
import { useState } from 'react'
import {
  CreateInviteIntent,
  InviteDays,
  type InviteDto,
  ListInvitesIntent,
  problemMessages,
  RevokeInviteIntent,
} from '@/api'
import { ApiHint } from '@/components/ApiHint'
import { toaster } from '@/components/ui/toaster'
import { useApiAction } from '@/hooks/useApiAction'
import { useIntentQuery } from '@/hooks/useIntentQuery'
import { useCampaign } from './CampaignContext'
import { inviteStatusLabel, inviteStatusPalette, inviteUrl } from './campaigns'

const formatDate = (iso: string) => new Date(iso).toLocaleString(undefined, {
  dateStyle: 'medium',
  timeStyle: 'short',
})

const dayLabel = (days: number) => (days === 1 ? '1 day' : `${days} days`)

/**
 * Invites of the campaign: the list (never with the link), a form for a new one and the new link, shown once
 */
export const InvitesPanel = () => {
  const {
    campaign,
    readOnly,
    reload,
  } = useCampaign()
  const invites = useIntentQuery(() => new ListInvitesIntent(campaign.id), `invites:${campaign.id}:${campaign.status}`)
  const create = useApiAction()
  const revoke = useApiAction()
  const [days, setDays] = useState<number>(7)
  const [created, setCreated] = useState<string | null>(null)
  const active = campaign.status === 'Active'
  const openCount = invites.data?.filter((invite) => invite.status === 'Open').length ?? 0

  const submit = async () => {
    const result = await create.run(new CreateInviteIntent(campaign.id, { days }))
    if (result.ok) {
      setCreated(inviteUrl(window.location.origin, result.data.path))
      invites.reload()
      reload()
    }
  }

  const revokeInvite = async (invite: InviteDto) => {
    const result = await revoke.run(new RevokeInviteIntent(campaign.id, invite.id), { success: 'Invite revoked' })
    if (result.ok) {
      invites.reload()
    }
  }

  return (
    <Card.Root>
      <Card.Body>
        <Stack gap='4'>
          <Heading size='md'>Invites</Heading>
          <Text
            fontSize='sm'
            color='fg.muted'
          >
            A campaign holds at most 8 players. Open invites count towards that limit.
          </Text>

          {!readOnly && !active && <Text color='fg.muted'>Invites need an active campaign.</Text>}
          {!readOnly && active && (
            <Stack gap='3'>
              <HStack
                gap='2'
                wrap='wrap'
              >
                <Text>Valid for</Text>
                {InviteDays.map((option) => (
                  <Button
                    key={option}
                    size='sm'
                    colorPalette='brand'
                    variant={days === option ? 'solid' : 'outline'}
                    onClick={() => setDays(option)}
                  >
                    {dayLabel(option)}
                  </Button>
                ))}
              </HStack>
              <Button
                colorPalette='brand'
                alignSelf='flex-start'
                loading={create.busy}
                onClick={submit}
              >
                Create invite
              </Button>
            </Stack>
          )}

          {created && (
            <NewLink
              url={created}
              onClose={() => setCreated(null)}
            />
          )}

          {invites.problem && <Text color='fg.error'>{problemMessages(invites.problem).join(' ')}</Text>}
          {invites.loading && !invites.data && <Spinner />}
          {invites.data?.length === 0 && <Text color='fg.muted'>No invites yet.</Text>}
          {invites.data && invites.data.length > 0 && (
            <Stack gap='2'>
              <Text
                fontSize='sm'
                color='fg.muted'
              >
                {openCount} open
              </Text>
              {invites.data.map((invite) => (
                <InviteRow
                  key={invite.id}
                  invite={invite}
                  canRevoke={!readOnly}
                  busy={revoke.busy}
                  onRevoke={revokeInvite}
                />
              ))}
            </Stack>
          )}
          <ApiHint>
            <code>GET|POST /api/campaigns/{'{id}'}/invites</code>, <code>DELETE …/invites/{'{inviteId}'}</code>
          </ApiHint>
        </Stack>
      </Card.Body>
    </Card.Root>
  )
}

interface InviteRowProps {
  invite: InviteDto
  canRevoke: boolean
  busy: boolean
  onRevoke: (invite: InviteDto) => void
}

const InviteRow = ({
  invite,
  canRevoke,
  busy,
  onRevoke,
}: InviteRowProps) => (
  <Flex
    gap='2'
    wrap='wrap'
    align='center'
    justify='space-between'
    borderWidth='1px'
    rounded='md'
    p='3'
  >
    <Stack
      gap='1'
      minW='0'
    >
      <HStack
        gap='2'
        wrap='wrap'
      >
        <Badge colorPalette={inviteStatusPalette(invite.status)}>{inviteStatusLabel(invite.status)}</Badge>
        <Text
          fontWeight='semibold'
          wordBreak='break-word'
        >
          {invite.label}
        </Text>
      </HStack>
      <Text
        fontSize='sm'
        color='fg.muted'
      >
        Created {formatDate(invite.createdAt)} · expires {formatDate(invite.expiresAt)}
      </Text>
    </Stack>
    {canRevoke && invite.status === 'Open' && (
      <Button
        size='sm'
        variant='outline'
        colorPalette='red'
        disabled={busy}
        onClick={() => onRevoke(invite)}
      >
        Revoke
      </Button>
    )}
  </Flex>
)

interface NewLinkProps {
  url: string
  onClose: () => void
}

/** The link of a new invite; the API never returns it again */
const NewLink = ({ url, onClose }: NewLinkProps) => {
  const canShare = typeof navigator.share === 'function'

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(url)
      toaster.create({
        type: 'success',
        title: 'Link copied',
      })
    }
    catch {
      toaster.create({
        type: 'error',
        title: 'Could not copy the link',
        description: 'Select the link and copy it by hand.',
      })
    }
  }

  const share = async () => {
    try {
      await navigator.share({ url })
    }
    catch {
      // closed by the user
    }
  }

  return (
    <Box
      borderWidth='1px'
      borderColor='brand.solid'
      rounded='md'
      p='3'
    >
      <Stack gap='2'>
        <Text fontWeight='semibold'>Invite link</Text>
        <Code
          p='2'
          wordBreak='break-all'
          whiteSpace='normal'
          userSelect='all'
        >
          {url}
        </Code>
        <Text
          fontSize='sm'
          color='fg.muted'
        >
          This link is shown only now. Copy it before you leave this page.
        </Text>
        <HStack
          gap='2'
          wrap='wrap'
        >
          <Button
            size='sm'
            colorPalette='brand'
            onClick={copy}
          >
            Copy
          </Button>
          {canShare && (
            <Button
              size='sm'
              variant='outline'
              onClick={share}
            >
              Share
            </Button>
          )}
          <Button
            size='sm'
            variant='ghost'
            onClick={onClose}
          >
            Hide
          </Button>
        </HStack>
      </Stack>
    </Box>
  )
}
