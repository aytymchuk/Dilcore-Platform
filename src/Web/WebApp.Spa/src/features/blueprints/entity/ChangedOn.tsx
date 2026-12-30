import { Link } from 'react-router'

import type { Base } from './inherited'
import type { Section } from './sections'

type Props = { bases: Base[]; listPath: string; section: Extract<Section, keyof Base> }

const what = { fields: 'Fields', relationships: 'Relationships' }

// Below a list: where what comes from a base is changed, one line for each base that has some.
export function ChangedOn({ bases, listPath, section }: Props) {
  return bases
    .filter((base) => base[section].length > 0)
    .map((base) => (
      <p key={base.id} className="text-[13px] wrap-anywhere text-muted-foreground">
        {what[section]} from {base.name} are changed on{' '}
        <Link
          to={`${listPath}/${base.id}/${section}`}
          className="text-primary-text underline underline-offset-2"
        >
          {base.name}
        </Link>
        .
      </p>
    ))
}
