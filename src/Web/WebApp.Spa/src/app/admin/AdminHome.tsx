import { useParams } from 'react-router'

import { useCurrentTenant } from '@/features/tenancy/workspace'

import type { AllowedGroup } from '../adminSection'
import { SectionList } from './SectionList'

function Title() {
  // The route has the parameter, so it is always there.
  const { tenant = '' } = useParams()
  // The layout shows no page before the workspace has answered.
  const { data } = useCurrentTenant(tenant)

  return (
    <div className="flex flex-col gap-1">
      <h1 className="text-2xl font-semibold break-words">Manage {data?.name ?? tenant}</h1>
      <p className="text-muted-foreground">
        Changes you make here affect everyone in this workspace.
      </p>
    </div>
  )
}

export function AdminHome({ groups }: { groups: AllowedGroup[] }) {
  const sections = groups.flatMap((group) => group.sections)

  return (
    <div className="flex flex-col gap-6">
      <Title />
      {sections.map(({ path, SetupStep }) => SetupStep && <SetupStep key={path} />)}
      {groups.map((group) => (
        <SectionList key={group.heading} {...group} />
      ))}
    </div>
  )
}
