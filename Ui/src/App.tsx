import { createBrowserRouter, Navigate, RouterProvider } from 'react-router'
import { AppShell, type RouteHandle } from '@/app/AppShell'
import { RequireAuth } from '@/app/RequireAuth'
import { AccountPage } from '@/pages/account/AccountPage'
import { CampaignPage } from '@/pages/campaigns/CampaignPage'
import { CampaignsPage } from '@/pages/campaigns/CampaignsPage'
import { InvitePage } from '@/pages/campaigns/InvitePage'
import { CharacterLayout } from '@/pages/character/CharacterLayout'
import { LevelUpPage } from '@/pages/character/LevelUpPage'
import { SheetPage } from '@/pages/character/SheetPage'
import { SettingsPage } from '@/pages/character/SettingsPage'
import { ShopPage } from '@/pages/character/ShopPage'
import { CharactersPage } from '@/pages/CharactersPage'
import { CreatorPage } from '@/pages/creator/CreatorPage'
import { ItemsPage } from '@/pages/ItemsPage'
import { LoginPage } from '@/pages/LoginPage'
import { SpellsPage } from '@/pages/SpellsPage'

const router = createBrowserRouter([
  {
    element: <AppShell />,
    children: [
      {
        path: '/login',
        element: <LoginPage />,
      },
      {
        element: <RequireAuth />,
        children: [
          {
            path: '/',
            element: (
              <Navigate
                to='/characters'
                replace
              />
            ),
          },
          {
            path: '/characters',
            element: <CharactersPage />,
          },
          {
            path: '/characters/new/:id?',
            element: <CreatorPage />,
          },
          {
            path: '/campaigns',
            element: <CampaignsPage />,
          },
          {
            path: '/campaigns/:id/:tab?',
            element: <CampaignPage />,
          },
          {
            path: '/invite/:token',
            element: <InvitePage />,
          },
          {
            path: '/account',
            element: <AccountPage />,
          },
          {
            path: '/spells',
            element: <SpellsPage />,
          },
          {
            path: '/items',
            element: <ItemsPage />,
          },
          {
            path: '/characters/:id',
            element: <CharacterLayout />,
            handle: { mobileNavigation: true } satisfies RouteHandle,
            children: [
              {
                index: true,
                element: (
                  <Navigate
                    to='sheet/overview'
                    replace
                  />
                ),
              },
              {
                path: 'sheet/:tab',
                element: <SheetPage />,
              },
              {
                path: 'level-up',
                element: <LevelUpPage />,
              },
              {
                path: 'shop',
                element: <ShopPage />,
              },
              {
                path: 'settings',
                element: <SettingsPage />,
              },
            ],
          },
        ],
      },
    ],
  },
])

const App = () => {
  return <RouterProvider router={router} />
}

export default App
