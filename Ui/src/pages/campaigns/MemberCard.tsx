import { Badge, Box, Button, Card, Flex, Heading, HStack, Stack, Text } from '@chakra-ui/react'
import {
  type CampaignMemberDto,
  DetachCharacterIntent,
  LeaveCampaignIntent,
  RemoveCampaignMemberIntent,
} from '@/api'
import { useApiAction } from '@/hooks/useApiAction'
import { AttachCharacterDialog } from './AttachCharacterDialog'
import { useCampaign } from './CampaignContext'
import { characterClasses } from './characterClasses'
import { ConfirmButton } from './ConfirmButton'
import { OfferHandoverButton } from './HandoverPanel'

type Write = LeaveCampaignIntent | RemoveCampaignMemberIntent | DetachCharacterIntent

export interface MemberCardProps {
  member: CampaignMemberDto
  /** The member is the signed in user */
  own: boolean
  onChanged: () => void
  onLeft: () => void
}

/**
 * The DM or a player with their characters; only the own card offers edits
 */
export const MemberCard = ({
  member,
  own,
  onChanged,
  onLeft,
}: MemberCardProps) => {
  const {
    campaign,
    isDm,
    readOnly,
  } = useCampaign()
  const { run } = useApiAction()
  const isPlayer = member.role === 'Player'

  const act = async (intent: Write, text: string) => {
    const result = await run(intent, { success: text })
    return result.ok
  }

  const leave = async () => {
    if (await act(new LeaveCampaignIntent(campaign.id), 'You left the campaign')) {
      onLeft()
      return true
    }

    return false
  }

  const changed = async (intent: Write, text: string) => {
    const done = await act(intent, text)
    if (done) {
      onChanged()
    }

    return done
  }

  const removePlayer = () => {
    return changed(new RemoveCampaignMemberIntent(campaign.id, member.userId), 'Player removed')
  }

  const detach = (characterId: string, name: string) => {
    return changed(new DetachCharacterIntent(campaign.id, characterId), `${name} removed`)
  }

  return (
    <Card.Root>
      <Card.Body gap='3'>
        <Flex
          wrap='wrap'
          gap='2'
          align='center'
          justify='space-between'
        >
          <HStack gap='2'>
            <Heading size='md'>{member.userName}</Heading>
            <Badge colorPalette={isPlayer ? undefined : 'brand'}>{isPlayer ? 'Player' : 'DM'}</Badge>
            {own && <Badge variant='outline'>You</Badge>}
          </HStack>
          {!readOnly && (
            <HStack
              wrap='wrap'
              gap='2'
            >
              {own && (
                <AttachCharacterDialog
                  campaignId={campaign.id}
                  attachedIds={member.characters.map((character) => character.id)}
                  onAttached={onChanged}
                />
              )}
              {own && isPlayer && (
                <ConfirmButton
                  label='Leave campaign'
                  title='Leave this campaign?'
                  colorPalette='red'
                  onConfirm={leave}
                >
                  Your characters stay yours but are no longer part of {campaign.name}.
                </ConfirmButton>
              )}
              {isDm && isPlayer && (
                <>
                  <OfferHandoverButton
                    userId={member.userId}
                    userName={member.userName}
                  />
                  <ConfirmButton
                    label='Remove'
                    title={`Remove ${member.userName}?`}
                    colorPalette='red'
                    onConfirm={removePlayer}
                  >
                    {member.userName} leaves the campaign; their characters stay theirs.
                  </ConfirmButton>
                </>
              )}
            </HStack>
          )}
        </Flex>

        {member.characters.length === 0 && <Text color='fg.muted'>No characters in this campaign.</Text>}
        <Stack gap='2'>
          {member.characters.map((character) => (
            <Flex
              key={character.id}
              wrap='wrap'
              gap='2'
              align='center'
              justify='space-between'
            >
              <Box
                flex='1'
                minW='0'
              >
                <Text fontWeight='medium'>{character.name}</Text>
                <Text
                  fontSize='sm'
                  color='fg.muted'
                >
                  {characterClasses(character.classes) || 'no class yet'}
                </Text>
              </Box>
              <Badge>Lvl {character.level}</Badge>
              {own && !readOnly && (
                <Button
                  size='xs'
                  variant='ghost'
                  colorPalette='red'
                  onClick={() => detach(character.id, character.name)}
                >
                  Remove
                </Button>
              )}
            </Flex>
          ))}
        </Stack>
      </Card.Body>
    </Card.Root>
  )
}
