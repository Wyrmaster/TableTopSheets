import { Button, Card, Heading, Spinner, Stack, Text } from '@chakra-ui/react'
import { useState } from 'react'
import { Link as RouterLink, useNavigate, useParams } from 'react-router'
import {
  AcceptInviteIntent,
  type InviteStatusEnum,
  ListCharactersIntent,
  PreviewInviteIntent,
  problemMessages,
} from '@/api'
import { ApiHint } from '@/components/ApiHint'
import { useApiAction } from '@/hooks/useApiAction'
import { useIntentQuery } from '@/hooks/useIntentQuery'
import { campaignRoute, isPlayable } from './campaigns'
import { InviteCharacterChoice } from './InviteCharacterChoice'

const closedMessages: Record<InviteStatusEnum, string> = {
  Open: '',
  Used: 'This invite was already used',
  Expired: 'This invite has expired',
  Revoked: 'This invite was revoked',
}

/**
 * Landing page of an invite link: shows the campaign and offers to join with an existing character, with a new one
 * (the invite is accepted first, the creator attaches the character afterwards) or without one
 */
export const InvitePage = () => {
  const { token = '' } = useParams()
  const preview = useIntentQuery(() => new PreviewInviteIntent(token), token)
  const data = preview.data
  const notFound = preview.problem?.status === 404

  return (
    <Stack
      gap='5'
      maxW='3xl'
      mx='auto'
      px={{
        base: '4',
        md: '6',
      }}
      py={{
        base: '5',
        md: '7',
      }}
    >
      {preview.loading && !data && <Spinner />}
      {notFound && <Closed message='Invite not found' />}
      {preview.problem && !notFound && <Text color='fg.error'>{problemMessages(preview.problem).join(' ')}</Text>}
      {data && data.status !== 'Open' && <Closed message={closedMessages[data.status]} />}
      {data?.status === 'Open' && (
        <OpenInvite
          token={token}
          campaignName={data.campaignName ?? ''}
          dmName={data.dmName ?? ''}
        />
      )}
      <ApiHint>
        <code>GET /api/invites/{'{token}'}</code>, <code>POST /api/invites/{'{token}'}/accept</code>
      </ApiHint>
    </Stack>
  )
}

const Closed = ({ message }: { message: string }) => (
  <Stack gap='3'>
    <Heading size='xl'>{message}</Heading>
    <Button
      asChild
      alignSelf='flex-start'
      variant='outline'
    >
      <RouterLink to='/campaigns'>Go to your campaigns</RouterLink>
    </Button>
  </Stack>
)

const OpenInvite = ({
  token,
  campaignName,
  dmName,
}: {
  token: string
  campaignName: string
  dmName: string
}) => {
  const navigate = useNavigate()
  const { run, busy } = useApiAction()
  const characters = useIntentQuery(
    () => new ListCharactersIntent({
      sort: 'name',
      pageSize: 100,
    }),
    'invite-characters',
  )
  const [selectedId, setSelectedId] = useState<string | null>(null)
  // drafts without a class (level 0) can't take part in a campaign yet
  const playable = characters.data?.items.filter(isPlayable) ?? []
  const selected = playable.find((character) => character.id === selectedId)

  const accept = async (characterId: string | null) => {
    const result = await run(
      new AcceptInviteIntent(token, characterId ? { characterId } : {}),
      { success: `Joined ${campaignName}` },
    )
    return result.ok ? result.data : null
  }

  const joinWith = async () => {
    const campaign = await accept(selected?.id ?? null)
    if (campaign) {
      navigate(campaignRoute(campaign.id))
    }
  }

  const createNew = async () => {
    const campaign = await accept(null)
    if (campaign) {
      navigate(`/characters/new?campaign=${encodeURIComponent(campaign.id)}`)
    }
  }

  const joinWithout = async () => {
    const campaign = await accept(null)
    if (campaign) {
      navigate(campaignRoute(campaign.id))
    }
  }

  return (
    <>
      <Stack gap='1'>
        <Heading size='2xl'>You are invited to {campaignName}</Heading>
        <Text color='fg.muted'>Run by {dmName}</Text>
      </Stack>

      <Card.Root>
        <Card.Body gap='3'>
          <Heading size='md'>Join with one of your characters</Heading>
          {characters.loading && !characters.data && <Spinner />}
          {characters.data && playable.length === 0 && (
            <Text color='fg.muted'>You have no finished characters yet.</Text>
          )}
          {playable.length > 0 && (
            <InviteCharacterChoice
              characters={playable}
              selectedId={selectedId}
              onSelect={setSelectedId}
            />
          )}
          <Button
            colorPalette='brand'
            alignSelf='flex-start'
            disabled={!selected}
            loading={busy}
            onClick={joinWith}
          >
            {selected ? `Join with ${selected.name}` : 'Join with a character'}
          </Button>
        </Card.Body>
      </Card.Root>

      <Card.Root>
        <Card.Body gap='3'>
          <Heading size='md'>Other ways to join</Heading>
          <Text color='fg.muted'>
            Create a new character right away, or join now and bring a character later.
          </Text>
          <Stack
            direction={{
              base: 'column',
              md: 'row',
            }}
            gap='2'
          >
            <Button
              variant='outline'
              disabled={busy}
              onClick={createNew}
            >
              Create a new character
            </Button>
            <Button
              variant='outline'
              disabled={busy}
              onClick={joinWithout}
            >
              Join without a character
            </Button>
          </Stack>
        </Card.Body>
      </Card.Root>
    </>
  )
}
