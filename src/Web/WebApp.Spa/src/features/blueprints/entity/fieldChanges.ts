import { allFields, childrenOf, type DraftField } from './fieldDraft'

export type Status = 'new' | 'changed'

type Counts = { added: number; changed: number; removed: number }

// A field that the person moved weighs a little less, so that it is the one named.
const weight = (field: DraftField) => (field.moved ? 999 : 1000)

// The fields that can stay where they are: the heaviest run that is still in the saved order.
function inPlace(fields: DraftField[], places: number[]) {
  const best: { total: number; before: number }[] = []
  fields.forEach((field, index) => {
    let before = -1
    for (let other = 0; other < index; other += 1) {
      if (places[other] < places[index] && (before < 0 || best[other].total > best[before].total)) {
        before = other
      }
    }

    best.push({ total: weight(field) + (before < 0 ? 0 : best[before].total), before })
  })

  return chainFrom(fields, best)
}

function chainFrom(fields: DraftField[], best: { total: number; before: number }[]) {
  const kept = new Set<string>()
  let index = best.reduce((top, { total }, at) => (total > (best[top]?.total ?? 0) ? at : top), 0)
  for (; index >= 0 && fields[index]; index = best[index].before) {
    kept.add(fields[index].key)
  }

  return kept
}

// The keys of saved fields whose place among their neighbours is another one.
function movedKeys(base: DraftField[], draft: DraftField[]): string[] {
  const order = base.map((field) => field.key)
  const saved = draft.filter((field) => order.includes(field.key))
  const places = saved.map((field) => order.indexOf(field.key))
  const kept = inPlace(saved, places)
  const here = saved.filter((field) => kept.has(field.key) === false).map((field) => field.key)
  const below = draft.flatMap((field) => {
    const before = base.find((other) => other.key === field.key)

    return before ? movedKeys(childrenOf(before), childrenOf(field)) : []
  })

  return [...here, ...below]
}

function isEdited(before: DraftField, now: DraftField) {
  return before.name !== now.name || before.description !== now.description
}

// What the draft does to the saved fields, at any level.
export function diffFields(base: DraftField[], draft: DraftField[]) {
  const saved = new Map(allFields(base).map((field) => [field.key, field]))
  const moved = new Set(movedKeys(base, draft))
  const status = new Map<string, Status>()
  const present = allFields(draft)
  for (const field of present) {
    const before = saved.get(field.key)
    if (before === undefined) {
      status.set(field.key, 'new')
      continue
    }

    if (isEdited(before, field) || moved.has(field.key)) {
      status.set(field.key, 'changed')
    }
  }

  return { status, ...countsOf(status, saved, present) }
}

function countsOf(
  status: Map<string, Status>,
  saved: Map<string, DraftField>,
  present: DraftField[],
) {
  const values = [...status.values()]
  const added = values.filter((value) => value === 'new').length
  const changed = values.length - added
  const keys = new Set(present.map((field) => field.key))
  const removed = [...saved.keys()].filter((key) => keys.has(key) === false).length

  return { added, changed, removed, isDirty: added + changed + removed > 0 }
}

export function countText({ added, changed, removed }: Counts) {
  const counts = [
    [added, 'added'],
    [changed, 'changed'],
    [removed, 'removed'],
  ] as const
  const parts = counts
    .filter(([count]) => count > 0)
    .map(([count, verb], index) => {
      const noun = count === 1 ? 'field ' : 'fields '

      return `${count} ${index === 0 ? noun : ''}${verb}`
    })

  return `Not saved yet: ${parts.join(', ')}`
}
