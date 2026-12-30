import { childrenOf, type DraftField } from './fieldDraft'
import type { RowErrors } from './fieldErrorPlaces'
import { levelNames } from './fieldNames'
import { holdsFields } from './fieldTypes'

export const removedNameError =
  'This schema name belongs to a field you removed. Choose another one.'

function emptyMessage(field: DraftField) {
  const kind = field.type === 'Array' ? 'list' : 'group'

  return `Add at least one field to this ${kind}.`
}

// What the API would refuse, or would take as the removed field, known before anything is sent.
export function localProblems(base: DraftField[], draft: DraftField[]) {
  const problems = new Map<string, RowErrors>()
  function check(fields: DraftField[], parentKey: string | null) {
    const { removed } = levelNames(base, draft, parentKey)
    for (const field of fields) {
      if (removed.has(field.schemaName.toLowerCase())) {
        problems.set(field.key, { schemaName: [removedNameError] })
      }

      if (holdsFields(field.type) && field.fields.length === 0) {
        problems.set(field.key, { other: [emptyMessage(field)] })
      }

      check(childrenOf(field), field.key)
    }
  }

  check(draft, null)

  return problems
}
