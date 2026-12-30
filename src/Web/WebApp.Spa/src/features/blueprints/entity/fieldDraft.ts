import { type FieldType, holdsFields } from './fieldTypes'

// A field as the API has it.
export type SavedField = {
  schemaName: string
  name: string
  type: FieldType
  description?: string | null
  fields?: SavedField[] | null
}

// A field as it will be saved.
export type DraftField = {
  key: string
  // The schema name of a saved field. A field without one is new.
  saved?: string
  // What the person typed in place of the generated schema name of a new field.
  schemaName: string
  name: string
  type: FieldType
  description: string
  fields: DraftField[]
  // Moved by the person, so that the diff names it rather than the ones it passed.
  moved?: boolean
}

// `from` keeps the keys of fields from elsewhere apart from those of the saved fields.
export function fromSaved(fields: SavedField[], path = '', from = 'saved'): DraftField[] {
  return fields.map((field) => {
    const below = path ? `${path}.${field.schemaName}` : field.schemaName

    return {
      key: `${from}:${below}`,
      saved: field.schemaName,
      schemaName: '',
      name: field.name,
      type: field.type,
      description: field.description ?? '',
      fields: fromSaved(field.fields ?? [], below, from),
    }
  })
}

let added = 0

export function newKey() {
  added += 1

  return `new:${added}`
}

// What was chosen for another type is kept, and ignored while the type has no fields.
export function childrenOf(field: DraftField) {
  return holdsFields(field.type) ? field.fields : []
}

export type Found = {
  field: DraftField
  parent?: DraftField
  siblings: DraftField[]
  index: number
  // The level of the field, from 1.
  depth: number
}

export function findField(
  fields: DraftField[],
  key: string,
  parent?: DraftField,
  depth = 1,
): Found | undefined {
  for (const [index, field] of fields.entries()) {
    const found =
      field.key === key
        ? { field, parent, siblings: fields, index, depth }
        : findField(childrenOf(field), key, field, depth + 1)
    if (found) {
      return found
    }
  }

  return undefined
}

// The keys of the fields above the one with this key, from the top.
export function ancestorsOf(fields: DraftField[], key: string): string[] {
  const parent = findField(fields, key)?.parent

  return parent ? [...ancestorsOf(fields, parent.key), parent.key] : []
}

// Changes the list of fields that hold the given key.
function inLevelOf(
  fields: DraftField[],
  key: string,
  change: (level: DraftField[]) => DraftField[],
): DraftField[] {
  if (fields.some((field) => field.key === key)) {
    return change(fields)
  }

  return fields.map((field) => ({ ...field, fields: inLevelOf(field.fields, key, change) }))
}

export function updateField(fields: DraftField[], key: string, changes: Partial<DraftField>) {
  return inLevelOf(fields, key, (level) =>
    level.map((field) => (field.key === key ? { ...field, ...changes } : field)),
  )
}

export function addField(
  fields: DraftField[],
  parentKey: string | null,
  field: DraftField,
): DraftField[] {
  if (parentKey === null) {
    return [...fields, field]
  }

  const parent = findField(fields, parentKey)?.field

  return parent ? updateField(fields, parentKey, { fields: [...parent.fields, field] }) : fields
}

export function removeField(fields: DraftField[], key: string) {
  return inLevelOf(fields, key, (level) => level.filter((field) => field.key !== key))
}

function swapped(level: DraftField[], key: string, offset: number) {
  const from = level.findIndex((field) => field.key === key)
  const to = from + offset
  if (to < 0 || to >= level.length) {
    return level
  }

  const next = [...level]
  next[from] = level[to]
  next[to] = { ...level[from], moved: true }

  return next
}

export function moveField(fields: DraftField[], key: string, offset: number) {
  return inLevelOf(fields, key, (level) => swapped(level, key, offset))
}

// Every field at any level, each before the fields it holds.
export function allFields(fields: DraftField[]): DraftField[] {
  return fields.flatMap((field) => [field, ...allFields(childrenOf(field))])
}
