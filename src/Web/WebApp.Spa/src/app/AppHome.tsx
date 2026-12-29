import { Link } from 'react-router'

import { usePermissions } from '@/features/identity/permissions'
import { FirstStep } from '@/shared/states/FirstStep'
import { QueryState } from '@/shared/states/QueryState'
import { Button } from '@/shared/ui/button'

import { adminAddress } from './areaMenus'
import { adminAccess } from './useArea'

type Props = { tenant: string; name: string }

function SetUpWorkspace({ tenant, name }: Props) {
  return (
    <FirstStep
      title="Set up your workspace"
      description={`${name} is empty. Start with what your team needs to keep track of.`}
    >
      <div>
        <Button asChild className="h-11 md:h-9">
          <Link to={adminAddress(tenant)}>Start setup</Link>
        </Button>
      </div>
    </FirstStep>
  )
}

function NothingYet({ name }: { name: string }) {
  return (
    <FirstStep
      title="Nothing here yet"
      description={`The owner of ${name} has not set up any pages. Check back later.`}
    />
  )
}

// The home of an empty workspace says what happens next. Which text is right depends on the
// permissions, so neither shows until they have answered.
export function AppHome(props: Props) {
  const permissions = usePermissions()

  return (
    <QueryState query={permissions}>
      {(granted) =>
        granted.includes(adminAccess) ? (
          <SetUpWorkspace {...props} />
        ) : (
          <NothingYet name={props.name} />
        )
      }
    </QueryState>
  )
}
