import { Suspense } from 'react'
import { Route, Routes } from 'react-router'

import { AccessDeniedState } from '@/shared/states/AccessDeniedState'
import { LoadingState } from '@/shared/states/LoadingState'
import { NotFoundState } from '@/shared/states/NotFoundState'

import { type AdminSection, allowedGroups } from '../adminSection'
import { useAdminSections } from '../adminSectionsContext'
import { AdminHome } from './AdminHome'

function sectionPage({ permission, Page }: AdminSection, granted: string[]) {
  if (granted.includes(permission)) {
    return (
      <Suspense fallback={<LoadingState />}>
        <Page />
      </Suspense>
    )
  }

  return <AccessDeniedState />
}

export default function AdminArea({ granted }: { granted: string[] }) {
  const sections = useAdminSections()

  return (
    <Routes>
      <Route index element={<AdminHome groups={allowedGroups(sections, granted)} />} />
      {sections.map((section) => (
        <Route
          key={section.path}
          path={`${section.path}/*`}
          element={sectionPage(section, granted)}
        />
      ))}
      <Route path="*" element={<NotFoundState />} />
    </Routes>
  )
}
