import { Navigate, useSearchParams } from 'react-router'

import { useRequestQuery } from '@/shared/data/useRequest'
import { FirstStep } from '@/shared/states/FirstStep'
import { QueryState } from '@/shared/states/QueryState'

import { EntityRow } from './EntityRow'
import { type EntityPage, getEntities } from './getEntities'
import { Pager } from './Pager'
import { pageSearch, readPage } from './pageSearch'

type Props = {
  tenant: string
  // The person may look at the entities and change nothing.
  isViewOnly: boolean
}

function hasNone({ totalCount }: EntityPage) {
  return totalCount === 0
}

// The first step comes with the popup that creates an entity.
const firstStep = (
  <FirstStep
    title="Nothing to keep track of yet"
    description="The things you keep track of, such as customers and orders, show here."
  />
)

function Header({ isViewOnly }: { isViewOnly: boolean }) {
  return (
    <>
      <div>
        <h1 className="text-2xl font-semibold">Entities</h1>
        <p className="text-muted-foreground">
          The things you keep track of, such as customers and orders.
        </p>
      </div>
      {isViewOnly && (
        <p className="rounded-md border bg-card p-3">
          You can look around here. Ask the workspace owner if you need to change something.
        </p>
      )}
    </>
  )
}

function Entities({ items, totalCount, pageSize, page }: EntityPage & { page: number }) {
  const lastPage = Math.ceil(totalCount / pageSize)
  // Entities were deleted, or the address was typed by hand.
  if (page > lastPage) {
    return <Navigate replace to={pageSearch(lastPage)} />
  }

  return (
    <>
      <ul className="border-t">
        {items.map((entity) => (
          <EntityRow key={entity.id} {...entity} />
        ))}
      </ul>
      <p className="text-[13px] leading-[18px] text-muted-foreground">
        {totalCount === 1 ? '1 entity' : `${totalCount} entities`}
      </p>
      {lastPage > 1 && <Pager page={page} lastPage={lastPage} />}
    </>
  )
}

export function EntityList({ tenant, isViewOnly }: Props) {
  const [search] = useSearchParams()
  const page = readPage(search)
  const entities = useRequestQuery(getEntities, { tenant, page })

  return (
    <QueryState
      query={entities}
      errorTitle="Entities could not be loaded"
      empty={{ when: hasNone, show: firstStep }}
    >
      {(answer) => (
        <div className="flex flex-col gap-6">
          <Header isViewOnly={isViewOnly} />
          <Entities {...answer} page={page} />
        </div>
      )}
    </QueryState>
  )
}
