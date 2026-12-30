import { generateSchemaName, isSchemaName } from '@/shared/blueprints/schemaName'

import { childrenOf, type DraftField } from './fieldDraft'

const maxLength = 64

export function needsTypedName(name: string) {
  return name.trim() !== '' && isSchemaName(generateSchemaName(name) ?? '') === false
}

// Lower case throughout, because the API compares schema names without regard to case.
export type LevelNames = {
  // Saved on this level and no longer in the draft.
  removed: Set<string>
  // Saved or in the draft on this level.
  used: Set<string>
}

const lower = (name: string) => name.toLowerCase()

function namesOfLevel(base: DraftField[], draft: DraftField[]): LevelNames {
  const kept = new Set(draft.flatMap((field) => (field.saved ? [lower(field.saved)] : [])))
  const saved = base.map((field) => lower(field.saved ?? ''))
  const typed = draft.flatMap((field) => (field.schemaName ? [lower(field.schemaName)] : []))

  return {
    removed: new Set(saved.filter((name) => kept.has(name) === false)),
    used: new Set([...saved, ...typed]),
  }
}

export function numbered(name: string, used: Set<string>) {
  for (let suffix = 2; ; suffix += 1) {
    const room = maxLength - String(suffix).length
    const candidate = `${name.slice(0, room)}${suffix}`
    if (used.has(lower(candidate)) === false) {
      return candidate
    }
  }
}

// The API writes a number from 2 on, over the end of a name that is as long as allowed.
function isNumberOf(generated: string, name: string) {
  const starts = Array.from(name, (_, at) => name.slice(at))

  return starts.some(
    (number) =>
      /^([2-9]|[1-9]\d+)$/.test(number) &&
      name === `${generated.slice(0, maxLength - number.length)}${number}`,
  )
}

// The API numbers a generated name that a removed field had, and takes a field saved under that
// number with the same display name for this one.
function leadsToRemoved(generated: string, removed: Set<string>) {
  const name = lower(generated)

  return [...removed].some((other) => other === name || isNumberOf(name, other))
}

// The schema name that a new field gets when it is left to be generated. One that could reach the
// data of a removed field is numbered here, so that the new field starts empty.
export function generatedName(name: string, level: LevelNames) {
  const generated = generateSchemaName(name)
  if (generated && leadsToRemoved(generated, level.removed)) {
    return { shown: numbered(generated, level.used), isNumbered: true }
  }

  return { shown: generated, isNumbered: false }
}

export type FieldName = {
  // Null when none can be made.
  shown: string | null
  // Left out when the API generates it.
  sent: string | undefined
}

function nameOf(field: DraftField, level: LevelNames): FieldName {
  const given = field.saved ?? field.schemaName
  if (given) {
    return { shown: given, sent: given }
  }

  const { shown, isNumbered } = generatedName(field.name, level)
  if (shown) {
    level.used.add(lower(shown))
  }

  return { shown, sent: isNumbered ? (shown ?? undefined) : undefined }
}

const isUnnamed = (field: DraftField) => field.saved === undefined && field.schemaName === ''

// A number must not be one that another field of the level generates from its own name.
function reserveGenerated(draft: DraftField[], level: LevelNames) {
  for (const field of draft.filter(isUnnamed)) {
    const generated = generateSchemaName(field.name)
    if (generated) {
      level.used.add(lower(generated))
    }
  }
}

function assignLevel(base: DraftField[], draft: DraftField[], names: Map<string, FieldName>) {
  const level = namesOfLevel(base, draft)
  reserveGenerated(draft, level)
  for (const field of draft) {
    names.set(field.key, nameOf(field, level))
    const before = base.find((other) => other.key === field.key)
    assignLevel(before?.fields ?? [], childrenOf(field), names)
  }
}

// The schema names of all fields of the draft, by key.
export function assignNames(base: DraftField[], draft: DraftField[]) {
  const names = new Map<string, FieldName>()
  assignLevel(base, draft, names)

  return names
}

function levelBelow(fields: DraftField[], key: string): DraftField[] | undefined {
  for (const field of fields) {
    const found = field.key === key ? field.fields : levelBelow(field.fields, key)
    if (found) {
      return found
    }
  }

  return undefined
}

// The names of one level, below the field with the key or at the top. A field that is being edited
// is left out, so that its own name does not count against it.
export function levelNames(
  base: DraftField[],
  draft: DraftField[],
  parentKey: string | null,
  editedKey?: string,
): LevelNames {
  const before = parentKey === null ? base : (levelBelow(base, parentKey) ?? [])
  const now = parentKey === null ? draft : (levelBelow(draft, parentKey) ?? [])
  const level = namesOfLevel(before, now)
  const names = assignNames(
    before,
    now.filter((field) => field.key !== editedKey),
  )
  names.forEach(({ shown }) => shown && level.used.add(lower(shown)))

  return level
}
