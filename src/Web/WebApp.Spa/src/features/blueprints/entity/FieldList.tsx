import { NoMatch } from '@/shared/states/NoMatch'

import type { DraftField } from './fieldDraft'
import { FieldRow } from './FieldRow'
import type { Tree } from './tree'

type Props = { tree: Tree; fields: DraftField[]; term: string; onClear: () => void }

export function FieldList({ tree, fields, term, onClear }: Props) {
  const shown = fields.filter((field) => tree.isShown(field.key))
  if (tree.isSearching && shown.length === 0) {
    return <NoMatch term={term.trim()} onClear={onClear} />
  }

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
    </ul>
  )
}
