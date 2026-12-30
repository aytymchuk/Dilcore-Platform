import { diffFields } from './fieldChanges'
import { allFields, childrenOf, type DraftField } from './fieldDraft'

type Level = { base: DraftField[]; mine: DraftField[]; latest: DraftField[] }

const byKey = (fields: DraftField[]) => new Map(fields.map((field) => [field.key, field]))

function merged(before: DraftField, mine: DraftField, theirs: DraftField): DraftField {
  const keep = (name: 'name' | 'description') =>
    mine[name] === before[name] ? theirs[name] : mine[name]
  const fields = rebaseLevel({ base: before.fields, mine: mine.fields, latest: theirs.fields })

  return {
    ...theirs,
    name: keep('name'),
    description: keep('description'),
    moved: mine.moved,
    fields,
  }
}

// Puts the fields that both have in my order, leaving theirs where they are.
function inMyOrder(result: DraftField[], { base, mine }: Level) {
  const here = byKey(result)
  const saved = byKey(base)
  const order = mine.flatMap((field) =>
    here.has(field.key) && saved.has(field.key) ? [field.key] : [],
  )
  const before = base.flatMap((field) => (order.includes(field.key) ? [field.key] : []))
  if (order.join() === before.join()) {
    return result
  }

  let next = 0

  return result.map((field) => (order.includes(field.key) ? here.get(order[next++])! : field))
}

// Whether their saved field is what my new one would be saved as. A schema name is compared only
// when it was typed.
function isSameAsNew(mine: DraftField, theirs: DraftField): boolean {
  const isNamedAlike =
    mine.schemaName === '' || mine.schemaName.toLowerCase() === theirs.saved?.toLowerCase()
  const isDescribedAlike =
    mine.name.trim() === theirs.name && mine.description.trim() === theirs.description
  const children = childrenOf(mine)
  const others = childrenOf(theirs)
  const isAlike =
    isNamedAlike &&
    isDescribedAlike &&
    mine.type === theirs.type &&
    children.length === others.length

  return isAlike && children.every((child, index) => isSameAsNew(child, others[index]))
}

// The new fields of mine that they already have, as when a save reached the server although it
// seemed to fail. Gives the key of theirs for the key of mine.
function alreadyTheirs({ base, mine, latest }: Level) {
  const saved = byKey(base)
  const added = latest.filter((field) => saved.has(field.key) === false)
  const found = new Map<string, string>()
  for (const field of mine.filter((other) => other.saved === undefined)) {
    const at = added.findIndex((theirs) => isSameAsNew(field, theirs))
    if (at >= 0) {
      found.set(field.key, added.splice(at, 1)[0].key)
    }
  }

  return found
}

// Each new field goes after the nearest field that stands before it in my draft.
function withMyNew(result: DraftField[], level: Level) {
  const { mine } = level
  const theirs = alreadyTheirs(level)
  const keyOf = (field: DraftField) => theirs.get(field.key) ?? field.key
  const next = [...result]
  mine.forEach((field, index) => {
    const isThere = field.saved !== undefined || theirs.has(field.key)
    if (isThere) {
      return
    }

    const keys = next.map((other) => other.key)
    const before = mine
      .slice(0, index)
      .reverse()
      .find((other) => keys.includes(keyOf(other)))
    next.splice(before ? keys.indexOf(keyOf(before)) + 1 : 0, 0, field)
  })

  return next
}

function rebaseLevel(level: Level): DraftField[] {
  const base = byKey(level.base)
  const mine = byKey(level.mine)
  const result = level.latest.flatMap((theirs) => {
    const before = base.get(theirs.key)
    if (before === undefined) {
      return [theirs]
    }

    const own = mine.get(theirs.key)

    return own ? [merged(before, own, theirs)] : []
  })

  return withMyNew(inMyOrder(result, level), level)
}

// The names of the saved fields that they removed although I had changed them or what they hold.
function droppedFrom(base: DraftField[], mine: DraftField[], latest: DraftField[]): string[] {
  const theirs = new Set(allFields(latest).map((field) => field.key))

  return mine.flatMap((field) => {
    const before = base.find((other) => other.key === field.key)
    if (before === undefined) {
      return []
    }

    if (theirs.has(field.key)) {
      return droppedFrom(before.fields, field.fields, latest)
    }

    return diffFields([before], [field]).isDirty || field.moved ? [field.name] : []
  })
}

// Applies what was changed to the latest fields. Where both changed a field, mine wins.
export function rebaseFields(base: DraftField[], mine: DraftField[], latest: DraftField[]) {
  return {
    fields: rebaseLevel({ base, mine, latest }),
    dropped: droppedFrom(base, mine, latest),
  }
}
