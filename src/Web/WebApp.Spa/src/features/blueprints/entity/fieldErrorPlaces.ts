import type { FieldErrors } from '@/shared/forms/fieldErrors'

import { childrenOf, type DraftField } from './fieldDraft'

// The messages of one field: those of an input of its popup, and the others.
export type RowErrors = Partial<Record<'name' | 'schemaName' | 'description' | 'other', string[]>>

const step = /^fields\[(\d+)\]$/i
const members: Record<string, keyof RowErrors> = {
  displayname: 'name',
  name: 'name',
  schemaname: 'schemaName',
  description: 'description',
}

// The key of the field that an error location such as `fields[2].Fields[0].Type` points at, in the
// fields that were sent. The list as a whole has the empty key.
function placeOf(location: string, sent: DraftField[]) {
  const parts = location.split('.')
  let level = sent
  let field: DraftField | undefined
  while (parts.length > 0) {
    const index = step.exec(parts[0])?.[1]
    if (index === undefined) {
      break
    }

    field = level[Number(index)]
    if (field === undefined) {
      return undefined
    }

    level = childrenOf(field)
    parts.shift()
  }

  const isList = /^(fields(\.count)?)?$/i.test(parts.join('.'))
  if (field === undefined) {
    return isList ? { key: '', member: 'other' as const } : undefined
  }

  const member = members[parts.join('.').toLowerCase()] ?? 'other'

  return { key: field.key, member }
}

export function placeErrors(errors: FieldErrors, sent: DraftField[]) {
  const byKey = new Map<string, RowErrors>()
  const general: FieldErrors = {}
  for (const [location, messages = []] of Object.entries(errors)) {
    const place = placeOf(location, sent)
    if (place === undefined) {
      general[location] = messages
      continue
    }

    const row = byKey.get(place.key) ?? {}
    row[place.member] = [...(row[place.member] ?? []), ...messages]
    byKey.set(place.key, row)
  }

  return { byKey, general }
}
