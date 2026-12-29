import { Navigate, useParams } from 'react-router'

import { useRequestQuery } from '@/shared/data/useRequest'
import { isRefused } from '@/shared/data/RequestError'
import { QueryState } from '@/shared/states/QueryState'

import { getEntity, isMissing } from './entity'
import { EntityView } from './EntityView'
import { MissingEntity } from './MissingEntity'
import type { PageProps } from './pageProps'
import { isSection, type Section } from './sections'

type Props = PageProps & { id: string; section: Section }

function LoadedEntity(props: Props) {
  const { tenant, id, listPath } = props
  const entity = useRequestQuery(getEntity, { workspace: tenant, id })
  if (isMissing(entity.error)) {
    return <MissingEntity listPath={listPath} />
  }

  // Once shown, the page stays also when asking again fails, so that nothing typed is lost.
  if (entity.data && isRefused(entity.error) === false) {
    return (
      <EntityView
        {...props}
        entity={entity.data}
        reload={() => entity.refetch()}
        isReloading={entity.isFetching}
      />
    )
  }

  return (
    <QueryState query={entity} errorTitle="The entity could not be loaded">
      {() => null}
    </QueryState>
  )
}

// The page of one entity, at `<list>/:id/:section`.
export function EntityPage(props: PageProps) {
  const { id = '', section } = useParams()
  if (section === undefined) {
    return <Navigate replace to={`${props.listPath}/${id}/fields`} />
  }

  if (isSection(section)) {
    // Another entity starts afresh, with nothing typed and no popup open.
    return <LoadedEntity key={id} {...props} id={id} section={section} />
  }

  return <MissingEntity listPath={props.listPath} />
}
