import { NoMatch } from '@/shared/states/NoMatch'

import type { DraftField } from './fieldDraft'
import { FieldRow } from './FieldRow'
import type { InheritedField } from './inherited'
import type { Tree } from './tree'

type Props = {
  tree: Tree
  fields: DraftField[]
  inherited: InheritedField[]
  term: string
  onClear: () => void
}

// Its own fields first, then those of the bases. Only its own ones can be moved.
export function FieldList({ tree, fields, inherited, term, onClear }: Props) {
  const shown = fields.filter((field) => tree.isShown(field.key))
  const below = inherited.filter(({ field }) => tree.isShown(field.key))
  if (tree.isSearching && shown.length + below.length === 0) {
    return <NoMatch term={term.trim()} onClear={onClear} />
  }

  const inheritedTree = { ...tree, isInherited: true }

  return (
    <ul aria-label="Fields" className="border-t">
      {shown.map((field, index) => (
        <FieldRow
          key={field.key}
          tree={tree}
          field={field}
          depth={0}
          index={index}
          count={shown.length}
        />
      ))}
      {below.map(({ field, from }, index) => (
        <FieldRow
          key={field.key}
          tree={inheritedTree}
          field={field}
          from={from}
          depth={0}
          index={index}
          count={below.length}
        />
      ))}
    </ul>
  )
}
