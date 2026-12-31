import { Link } from 'react-router'

import { directDerived } from './diagram'
import type { Entity } from './entity'

// A sentence for each entity that is directly based on this one.
export function BaseForRows({ entity, listPath }: { entity: Entity; listPath: string }) {
  return directDerived(entity).map(({ id, name }) => (
    <li key={id} className="border-b py-3 wrap-anywhere">
      Base for{' '}
      <Link
        to={`${listPath}/${id}/relationships`}
        className="text-primary-text underline underline-offset-2"
      >
        {name}
      </Link>
    </li>
  ))
}
