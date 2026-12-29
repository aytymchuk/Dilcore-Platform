import type { ReactNode } from 'react'

import { useProfile } from '@/features/identity/profile'
import { MainMenu } from '@/shared/navigation/MainMenu'
import { MenuStateProvider } from '@/shared/navigation/MenuStateProvider'

import { allowedGroups } from './adminSection'
import { useAdminSections } from './adminSectionsContext'
import { adminMenu, appMenu } from './areaMenus'
import { PageBody } from './PageBody'
import { useArea } from './useArea'

// The menu of the area around its page.
export function AreaFrame({ tenant, children }: { tenant: string; children: ReactNode }) {
  const { isAdmin, granted } = useArea()
  const sections = useAdminSections()
  // The route guard has the profile before any workspace page is shown.
  const userId = useProfile().data?.id ?? ''
  const menu = isAdmin ? adminMenu(tenant, allowedGroups(sections, granted)) : appMenu(tenant)

  return (
    <MenuStateProvider key={userId} userId={userId}>
      <MainMenu label={isAdmin ? 'Admin' : 'App'} menu={menu}>
        <PageBody>{children}</PageBody>
      </MainMenu>
    </MenuStateProvider>
  )
}
