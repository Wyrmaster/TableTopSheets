import { Spinner, Stack, Text } from '@chakra-ui/react'
import { useNavigate } from 'react-router'
import { ListCampaignMembersIntent, problemMessages } from '@/api'
import { ApiHint } from '@/components/ApiHint'
import { useIntentQuery } from '@/hooks/useIntentQuery'
import { useCampaign } from './CampaignContext'
import { MemberCard } from './MemberCard'

/**
 * The DM and the players with their characters; own characters can be added and removed
 */
export const PlayersTab = () => {
  const { campaign, userId } = useCampaign()
  const navigate = useNavigate()
  const key = `${campaign.id}:${campaign.role}:${campaign.status}`
  const members = useIntentQuery(() => new ListCampaignMembersIntent(campaign.id), key)
  const sorted = [...(members.data ?? [])].sort((a, b) => Number(b.role === 'Dm') - Number(a.role === 'Dm'))

  return (
    <Stack gap='4'>
      {members.problem && <Text color='fg.error'>{problemMessages(members.problem).join(' ')}</Text>}
      {members.loading && !members.data && <Spinner />}
      {sorted.map((member) => (
        <MemberCard
          key={member.userId}
          member={member}
          own={member.userId === userId}
          onChanged={members.reload}
          onLeft={() => navigate('/campaigns')}
        />
      ))}
      <ApiHint>
        <code>GET /api/campaigns/{'{id}'}/members</code>, <code>DELETE /api/campaigns/{'{id}'}/members/me</code>,{' '}
        <code>POST|DELETE /api/campaigns/{'{id}'}/characters/{'{characterId}'}</code>,{' '}
        <code>POST|DELETE /api/campaigns/{'{id}'}/handover</code>
      </ApiHint>
    </Stack>
  )
}
