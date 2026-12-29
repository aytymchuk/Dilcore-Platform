import { type EntityTexts, validateEntityTexts } from '@/shared/blueprints/entityTexts'
import type { FieldErrors } from '@/shared/forms/fieldErrors'

import type { Entity } from './entity'

export type Values = EntityTexts & {
  tags: string[]
  // Typed, and not yet added to the tags.
  newTag: string
  baseOnly: boolean
}

// What was typed, and the version of the entity that it was typed over.
export type Draft = { base: Entity; values: Values }

// The limits of the tags in Blueprints.Contracts.
const maxTags = 20
const tagFormat = /^[a-zA-Z0-9_-]{1,64}$/

export function valuesOf({ name, description, tags, baseOnly }: Entity): Values {
  return { name, description: description ?? '', tags, newTag: '', baseOnly }
}

// What would be sent: without spaces at either end, and with a tag that is still being typed.
export function changeOf({ name, description, tags, newTag, baseOnly }: Values) {
  const typed = newTag.trim()
  const all = typed && !tags.includes(typed) ? [...tags, typed] : tags

  return { name: name.trim(), description: description.trim(), tags: all, baseOnly }
}

export function differs(first: Values, second: Values) {
  return JSON.stringify(changeOf(first)) !== JSON.stringify(changeOf(second))
}

function tagErrors(tags: string[]): FieldErrors {
  if (tags.length > maxTags) {
    return { tags: [`An entity has at most ${maxTags} tags.`] }
  }

  if (tags.every((tag) => tagFormat.test(tag))) {
    return {}
  }

  return { tags: ['A tag holds only English letters, digits, - and _, up to 64.'] }
}

export function checkValues(values: Values): FieldErrors {
  return { ...validateEntityTexts(values).errors, ...tagErrors(changeOf(values).tags) }
}

// A draft with nothing typed follows the latest version. One with anything typed keeps its own, so
// that typing is not undone, and saving over someone else's change is refused.
export function currentDraft(held: Draft | null, latest: Entity): Draft {
  if (held && JSON.stringify(held.values) !== JSON.stringify(valuesOf(held.base))) {
    return held
  }

  return { base: latest, values: valuesOf(latest) }
}

// Keeps what was changed and takes the rest from the latest version.
export function rebase({ base, values }: Draft, latest: Entity): Draft {
  const before = valuesOf(base)
  const now = valuesOf(latest)
  const keep = <K extends keyof Values>(field: K) =>
    JSON.stringify(values[field]) === JSON.stringify(before[field]) ? now[field] : values[field]

  return {
    base: latest,
    values: {
      name: keep('name'),
      description: keep('description'),
      tags: keep('tags'),
      newTag: values.newTag,
      baseOnly: keep('baseOnly'),
    },
  }
}
