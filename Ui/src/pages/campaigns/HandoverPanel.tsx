import { Alert, Button, HStack } from '@chakra-ui/react'
import {
  AcceptHandoverIntent,
  DeclineHandoverIntent,
  ProposeHandoverIntent,
  WithdrawHandoverIntent,
} from '@/api'
import { useApiAction } from '@/hooks/useApiAction'
import { useCampaign } from './CampaignContext'
import { ConfirmButton } from './ConfirmButton'

/**
 * Banner of a pending DM role offer: the DM can withdraw it, the offered player can accept or decline it
 *
 * @param userId id of the signed in user
 */
type Answer = AcceptHandoverIntent | DeclineHandoverIntent | WithdrawHandoverIntent

export const HandoverPanel = ({ userId }: { userId: string | undefined }) => {
  const {
    campaign,
    isDm,
    readOnly,
    reload,
  } = useCampaign()
  const { run, busy } = useApiAction()
  const handover = campaign.handover
  if (!handover || readOnly) {
    return null
  }

  const settle = async (intent: Answer, text: string) => {
    const result = await run(intent, { success: text })
    if (result.ok) {
      reload()
    }

    return result.ok
  }

  if (isDm) {
    return (
      <Alert.Root status='info'>
        <Alert.Indicator />
        <Alert.Title flex='1'>DM role offered to {handover.toUserName}</Alert.Title>
        <Button
          size='sm'
          variant='outline'
          loading={busy}
          onClick={() => settle(new WithdrawHandoverIntent(campaign.id), 'Offer withdrawn')}
        >
          Withdraw
        </Button>
      </Alert.Root>
    )
  }

  if (handover.toUserId !== userId) {
    return null
  }

  return (
    <Alert.Root status='info'>
      <Alert.Indicator />
      <Alert.Title flex='1'>The DM offers you the DM role</Alert.Title>
      <HStack
        wrap='wrap'
        gap='2'
      >
        <ConfirmButton
          label='Accept'
          title='Become the DM?'
          colorPalette='brand'
          variant='solid'
          onConfirm={() => settle(new AcceptHandoverIntent(campaign.id), 'You are the DM now')}
        >
          You become the DM of {campaign.name} and the current DM becomes a player.
        </ConfirmButton>
        <Button
          size='sm'
          variant='outline'
          loading={busy}
          onClick={() => settle(new DeclineHandoverIntent(campaign.id), 'Offer declined')}
        >
          Decline
        </Button>
      </HStack>
    </Alert.Root>
  )
}

/**
 * Button for the DM to offer the role to a player; only while no offer is pending
 *
 * @param userId id of the player
 * @param userName name of the player
 */
export const OfferHandoverButton = ({ userId, userName }: { userId: string, userName: string }) => {
  const {
    campaign,
    isDm,
    readOnly,
    reload,
  } = useCampaign()
  const { run } = useApiAction()
  if (!isDm || readOnly || campaign.handover) {
    return null
  }

  const offer = async () => {
    const intent = new ProposeHandoverIntent(campaign.id, { toUserId: userId })
    const result = await run(intent, { success: 'DM role offered' })
    if (result.ok) {
      reload()
    }

    return result.ok
  }

  return (
    <ConfirmButton
      label='Offer DM role'
      title={`Offer the DM role to ${userName}?`}
      confirmLabel='Offer'
      onConfirm={offer}
    >
      {userName} becomes the DM only after accepting; you can withdraw the offer until then.
    </ConfirmButton>
  )
}
