import { type ReactNode, useRef } from 'react'
import { Navigate } from 'react-router'

import { isRefused } from '@/shared/data/RequestError'
import { useRequestQuery } from '@/shared/data/useRequest'
import { FirstStep } from '@/shared/states/FirstStep'
import { NoMatch } from '@/shared/states/NoMatch'
import { QueryState } from '@/shared/states/QueryState'

import { EntityFilters } from './EntityFilters'
import { EntityRow } from './EntityRow'
import { type EntityPage, getEntities, getEntityTags } from './getEntities'
import { Pager } from './Pager'
import { addressOf, isFiltered, noFilters } from './pageSearch'
import { useListAddress } from './useListAddress'

type Props = {
  tenant: string
  // The person may look at the entities and change nothing.
  isViewOnly: boolean
  // The button that creates an entity, for a person who may.
  create?: ReactNode
}

function hasNone({ hasEntities }: EntityPage) {
  return hasEntities === false
}

function firstStep({ isViewOnly, create }: Pick<Props, 'isViewOnly' | 'create'>) {
  if (isViewOnly) {
    return (
      <FirstStep
        title="Nothing to keep track of yet"
        description="The things you keep track of, such as customers and orders, show here."
      />
    )
  }

  return (
    <FirstStep
      title="What do you want to keep track of?"
      description="Start with one thing. You add its fields next."
    >
      <div>{create}</div>
    </FirstStep>
  )
}

function Header({ isViewOnly, create }: Pick<Props, 'isViewOnly' | 'create'>) {
  return (
    <>
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold">Entities</h1>
          <p className="text-muted-foreground">
            The things you keep track of, such as customers and orders.
          </p>
        </div>
        {isViewOnly === false && create}
      </div>
      {isViewOnly && (
        <p className="rounded-md border bg-card p-3">
          You can look around here. Ask the workspace owner if you need to change something.
        </p>
      )}
    </>
  )
}

type ResultsProps = {
  answer: EntityPage
  // The answer is to an earlier question, and the one to this is on its way.
  isAwaiting: boolean
  onClear: () => void
}

function Results({ answer, isAwaiting, onClear }: ResultsProps) {
  const { items, totalCount, pageSize, asked } = answer
  const lastPage = Math.max(1, Math.ceil(totalCount / pageSize))
  // Entities were deleted, or the address was typed by hand.
  const isPastTheEnd = isAwaiting === false && asked.page > lastPage
  if (isPastTheEnd) {
    return <Navigate replace to={addressOf({ ...asked, page: lastPage })} />
  }

  if (totalCount === 0) {
    const hasFilters = isFiltered({ ...asked, search: '' })

    return <NoMatch term={asked.search} hasFilters={hasFilters} onClear={onClear} />
  }

  return (
    <>
      <ul className="border-t" aria-busy={isAwaiting}>
        {items.map((entity) => (
          <EntityRow key={entity.id} {...entity} />
        ))}
      </ul>
      <p className="text-[13px] leading-[18px] text-muted-foreground">
        {totalCount === 1 ? '1 entity' : `${totalCount} entities`}
      </p>
      {lastPage > 1 && <Pager address={asked} lastPage={lastPage} />}
    </>
  )
}

export function EntityList({ tenant, isViewOnly, create }: Props) {
  const { address, narrow } = useListAddress()
  const entities = useRequestQuery(getEntities, { tenant, ...address }, { keepPrevious: true })
  const tags = useRequestQuery(getEntityTags, { tenant })
  const searchBox = useRef<HTMLInputElement>(null)

  // The button that cleared goes away, so the focus goes to the search.
  function clear() {
    narrow(noFilters)
    searchBox.current?.focus()
  }

  return (
    <QueryState
      query={entities}
      errorTitle="Entities could not be loaded"
      empty={{ when: hasNone, show: firstStep({ isViewOnly, create }) }}
    >
      {(answer) => (
        <div className="flex flex-col gap-6">
          <Header isViewOnly={isViewOnly} create={create} />
          <EntityFilters
            filters={address}
            // Tags loaded before a refusal are not shown.
            tags={isRefused(tags.error) ? [] : (tags.data?.tags ?? [])}
            searchBox={searchBox}
            onChange={narrow}
          />
          <Results answer={answer} isAwaiting={entities.isPlaceholderData} onClear={clear} />
        </div>
      )}
    </QueryState>
  )
}
