import { diffFields } from './fieldChanges'
import { allFields, childrenOf, type DraftField } from './fieldDraft'

// One level of the fields. Sent holds the level as it was in each save that may have reached the
// server, the newest first.
type Level = {
  base: DraftField[]
  mine: DraftField[]
  latest: DraftField[]
  sent: DraftField[][]
}

const byKey = (fields: DraftField[]) => new Map(fields.map((field) => [field.key, field]))

// The fields below the one with this key, in each level that was sent.
function sentBelow(sent: DraftField[][], key: string) {
  return sent.flatMap((level) => {
    const field = level.find((other) => other.key === key)

    return field ? [field.fields] : []
  })
}

function merged(before: DraftField, mine: DraftField, theirs: DraftField, sent: DraftField[][]) {
  const keep = (name: 'name' | 'description') =>
    mine[name] === before[name] ? theirs[name] : mine[name]
  const fields = rebaseLevel({
    base: before.fields,
    mine: mine.fields,
    latest: theirs.fields,
    sent: sentBelow(sent, mine.key),
  })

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

// A new field of mine that they already have, as when a save reached the server although it
// seemed to fail. Sent is the version of it that reached them, out of the level that was sent.
type Match = { sent: DraftField; theirs: DraftField; level: DraftField[] }

// What was sent, the newest first, and then what I have now. A version with another type or
// schema name than mine is left out, so that such a change is not lost without a word.
function versionsOf(field: DraftField, { mine, sent }: Level) {
  return [...sent, mine].flatMap((level) => {
    const version = level.find((other) => other.key === field.key)
    const isUsable = version?.type === field.type && version.schemaName === field.schemaName

    return version && isUsable ? [{ sent: version, level }] : []
  })
}

function matchOf(field: DraftField, level: Level, added: DraftField[]): Match | undefined {
  for (const version of versionsOf(field, level)) {
    const at = added.findIndex((theirs) => isSameAsNew(version.sent, theirs))
    if (at >= 0) {
      return { ...version, theirs: added.splice(at, 1)[0] }
    }
  }

  return undefined
}

function matchesOf(level: Level): Match[] {
  const saved = byKey(level.base)
  const added = level.latest.filter((theirs) => saved.has(theirs.key) === false)

  return level.mine
    .filter((field) => field.saved === undefined)
    .flatMap((field) => matchOf(field, level, added) ?? [])
}

// The keys of a matched field and of all that it holds, each with their field.
function pairsOf(sent: DraftField, theirs: DraftField): [string, DraftField][] {
  const others = childrenOf(theirs)
  const below = childrenOf(sent).flatMap((child, index) => pairsOf(child, others[index]))

  return [[sent.key, theirs], ...below]
}

// A field that reached them is a saved one, under their key.
function adopted(field: DraftField, pairs: Map<string, DraftField>): DraftField {
  const fields = field.fields.map((child) => adopted(child, pairs))
  const theirs = pairs.get(field.key)
  if (theirs) {
    return { ...field, key: theirs.key, saved: theirs.saved, schemaName: '', fields }
  }

  return { ...field, fields }
}

// The fields that the matched ones are changed from, in the order in which they were sent.
function baseWith({ base }: Level, matches: Match[], pairs: Map<string, DraftField>) {
  const before = byKey(base)
  const reached = byKey(matches.map(({ sent }) => ({ ...adopted(sent, pairs), moved: false })))
  const order = matches[0].level.map((field) => pairs.get(field.key)?.key ?? field.key)
  const ordered = order.flatMap((key) => before.get(key) ?? reached.get(key) ?? [])
  const unsent = base.filter((field) => order.includes(field.key) === false)

  return [...ordered, ...unsent]
}

// Treats the new fields that they already have as saved ones, so that what was changed since
// they were sent applies to them.
function withReached(level: Level): Level {
  const matches = matchesOf(level)
  if (matches.length === 0) {
    return level
  }

  const pairs = new Map(matches.flatMap(({ sent, theirs }) => pairsOf(sent, theirs)))
  const adopt = (fields: DraftField[]) => fields.map((field) => adopted(field, pairs))

  return {
    base: baseWith(level, matches, pairs),
    mine: adopt(level.mine),
    latest: level.latest,
    sent: level.sent.map(adopt),
  }
}

// Each new field goes after the nearest field that stands before it in my draft.
function withMyNew(result: DraftField[], { mine }: Level) {
  const next = [...result]
  mine.forEach((field, index) => {
    if (field.saved !== undefined) {
      return
    }

    const keys = next.map((other) => other.key)
    const before = mine
      .slice(0, index)
      .reverse()
      .find((other) => keys.includes(other.key))
    next.splice(before ? keys.indexOf(before.key) + 1 : 0, 0, field)
  })

  return next
}

function rebaseLevel(unmatched: Level): DraftField[] {
  const level = withReached(unmatched)
  const base = byKey(level.base)
  const mine = byKey(level.mine)
  const result = level.latest.flatMap((theirs) => {
    const before = base.get(theirs.key)
    if (before === undefined) {
      return [theirs]
    }

    const own = mine.get(theirs.key)

    return own ? [merged(before, own, theirs, level.sent)] : []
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
export function rebaseFields(
  base: DraftField[],
  mine: DraftField[],
  latest: DraftField[],
  sent: DraftField[][] = [],
) {
  return {
    fields: rebaseLevel({ base, mine, latest, sent }),
    dropped: droppedFrom(base, mine, latest),
  }
}
