import {
  Alert,
  Badge,
  Box,
  Button,
  Flex,
  Heading,
  HStack,
  Spinner,
  Stack,
  Text,
} from '@chakra-ui/react'
import { useMemo } from 'react'
import { Navigate, NavLink, useParams } from 'react-router'
import {
  ArchiveCampaignIntent,
  type CampaignDto,
  type CampaignStatusEnum,
  GetCampaignIntent,
  GetCurrentUserIntent,
  type Intent,
  problemMessages,
  ReactivateCampaignIntent,
  StartCampaignIntent,
} from '@/api'
import { Icon } from '@/components/Icon'
import { lockIcon } from '@/components/icons'
import { useApiAction } from '@/hooks/useApiAction'
import { useIntentQuery } from '@/hooks/useIntentQuery'
import {
  type CampaignTabKey,
  campaignRoute,
  isReadOnly,
  roleLabel,
  statusLabel,
  statusPalette,
  tabsFor,
} from './campaigns'
import { ConfirmButton } from './ConfirmButton'
import { CampaignContext, type CampaignContextValue, useCampaign } from './CampaignContext'
import { HandoverPanel } from './HandoverPanel'
import { PlayersTab } from './PlayersTab'
import { PrivateNotesTab } from './PrivateNotesTab'
import { SettingsTab } from './SettingsTab'
import { StoryTab } from './StoryTab'

/**
 * A campaign: header with name, status and the DM's lifecycle button, a read-only banner when it is archived, and the
 * tabs Story, Players, My notes and (DM only) Settings
 */
export const CampaignPage = () => {
  const { id = '', tab } = useParams()
  const campaign = useIntentQuery(() => new GetCampaignIntent(id), id)
  const me = useIntentQuery(() => new GetCurrentUserIntent(), 'me')
  const userId = me.data?.id

  const context = useMemo<CampaignContextValue | null>(() => {
    if (!campaign.data) {
      return null
    }

    return {
      campaign: campaign.data,
      userId,
      isDm: campaign.data.role === 'Dm',
      readOnly: isReadOnly(campaign.data.status),
      reload: campaign.reload,
    }
  }, [campaign.data, campaign.reload, userId])

  if (campaign.problem) {
    return (
      <Box p='6'>
        <Text color='fg.error'>{problemMessages(campaign.problem).join(' ')}</Text>
      </Box>
    )
  }

  if (!context) {
    return (
      <Box p='6'>
        <Spinner />
      </Box>
    )
  }

  const tabs = tabsFor(context.campaign.role)
  const active = tabs.find((entry) => entry.key === tab)
  if (!active) {
    return (
      <Navigate
        to={campaignRoute(id)}
        replace
      />
    )
  }

  return (
    <CampaignContext.Provider value={context}>
      <Stack
        gap='4'
        px={{
          base: '4',
          md: '6',
        }}
        py={{
          base: '4',
          md: '6',
        }}
      >
        <Header campaign={context.campaign} />
        {context.readOnly && (
          <Alert.Root status='warning'>
            <Alert.Indicator>
              <Icon path={lockIcon} />
            </Alert.Indicator>
            <Alert.Content>
              <Alert.Title>This campaign is archived</Alert.Title>
              <Alert.Description>
                Everything is read-only. The DM can reactivate it to continue.
              </Alert.Description>
            </Alert.Content>
          </Alert.Root>
        )}
        <HandoverPanel userId={userId} />
        <TabBar
          campaignId={id}
          tabs={tabs.map((entry) => ({
            key: entry.key,
            label: entry.label,
          }))}
        />
        <Box minW='0'>{renderTab(active.key)}</Box>
      </Stack>
    </CampaignContext.Provider>
  )
}

const renderTab = (key: CampaignTabKey) => {
  switch (key) {
    case 'players':
      return <PlayersTab />
    case 'notes':
      return <PrivateNotesTab />
    case 'settings':
      return <SettingsTab />
    default:
      return <StoryTab />
  }
}

const Header = ({ campaign }: { campaign: CampaignDto }) => (
  <Flex
    wrap='wrap'
    gap='3'
    align='center'
    justify='space-between'
  >
    <Box minW='0'>
      <Heading
        size='2xl'
        wordBreak='break-word'
      >
        {campaign.name}
      </Heading>
      <HStack
        gap='2'
        wrap='wrap'
        mt='1'
      >
        <Badge colorPalette={statusPalette(campaign.status)}>{statusLabel(campaign.status)}</Badge>
        <Badge variant='outline'>{roleLabel(campaign.role)}</Badge>
        <Text
          fontSize='sm'
          color='fg.muted'
        >
          DM {campaign.dmName} · {campaign.playerCount} players
        </Text>
      </HStack>
    </Box>
    {campaign.role === 'Dm' && <LifecycleButton campaign={campaign} />}
  </Flex>
)

interface Lifecycle {
  label: string
  colorPalette: string
  variant: 'solid' | 'outline'
  intent: (campaignId: string) => Intent<CampaignDto>
  /** Text of the confirmation; archiving has side effects, so it asks first */
  confirm?: string
}

/** What the DM's button does per status */
const Lifecycles: Record<CampaignStatusEnum, Lifecycle> = {
  Draft: {
    label: 'Start campaign',
    colorPalette: 'brand',
    variant: 'solid',
    intent: (campaignId) => new StartCampaignIntent(campaignId),
  },
  Active: {
    label: 'Archive',
    colorPalette: 'orange',
    variant: 'outline',
    intent: (campaignId) => new ArchiveCampaignIntent(campaignId),
    confirm: 'The campaign becomes read-only for everyone, every open invite is revoked and a pending DM '
      + 'handover offer is withdrawn. You can reactivate it later, but revoked invites stay revoked.',
  },
  Archived: {
    label: 'Reactivate',
    colorPalette: 'brand',
    variant: 'solid',
    intent: (campaignId) => new ReactivateCampaignIntent(campaignId),
  },
}

/**
 * Start (Draft), Archive (Active, after a confirmation) or Reactivate (Archived); only the DM sees it
 */
const LifecycleButton = ({ campaign }: { campaign: CampaignDto }) => {
  const { reload } = useCampaign()
  const { run, busy } = useApiAction()
  const lifecycle = Lifecycles[campaign.status]

  const change = async (): Promise<boolean> => {
    const result = await run(lifecycle.intent(campaign.id))
    if (result.ok) {
      reload()
    }

    return result.ok
  }

  if (lifecycle.confirm) {
    return (
      <ConfirmButton
        label={lifecycle.label}
        title={`${lifecycle.label} campaign?`}
        colorPalette={lifecycle.colorPalette}
        onConfirm={change}
      >
        {lifecycle.confirm}
      </ConfirmButton>
    )
  }

  return (
    <Button
      colorPalette={lifecycle.colorPalette}
      variant={lifecycle.variant}
      loading={busy}
      onClick={change}
    >
      {lifecycle.label}
    </Button>
  )
}

const TabBar = ({ campaignId, tabs }: { campaignId: string, tabs: { key: CampaignTabKey, label: string }[] }) => (
  <HStack
    gap='1'
    borderBottomWidth='1px'
    overflowX='auto'
  >
    {tabs.map((entry) => (
      <NavLink
        key={entry.key}
        to={campaignRoute(campaignId, entry.key)}
        replace
      >
        {({ isActive }) => (
          <Button
            as='span'
            size='sm'
            variant={isActive ? 'subtle' : 'ghost'}
            colorPalette={isActive ? 'brand' : undefined}
          >
            {entry.label}
          </Button>
        )}
      </NavLink>
    ))}
  </HStack>
)
