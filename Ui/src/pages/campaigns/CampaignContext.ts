import { createContext, useContext } from 'react'
import type { CampaignDto } from '@/api'

/** The open campaign for the tabs of a campaign page */
export interface CampaignContextValue {
  campaign: CampaignDto
  /** Id of the signed in user (undefined until loaded) */
  userId: string | undefined
  /** The signed in user is the DM */
  isDm: boolean
  /** Archived: every edit control is hidden and every write is refused by the API */
  readOnly: boolean
  /** Load the campaign again (after a write that changes its status, name, players or handover) */
  reload: () => void
}

export const CampaignContext = createContext<CampaignContextValue | null>(null)

/**
 * The open campaign; only for components below the campaign page
 */
export const useCampaign = (): CampaignContextValue => {
  const value = useContext(CampaignContext)
  if (!value) {
    throw new Error('useCampaign needs a CampaignContext')
  }

  return value
}
