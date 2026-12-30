import { lowerName, pluralName, type RelationshipType } from './relationshipSentences'

// The limit of a relationship's name, as in the relationship validators of Blueprints.Contracts.
const maxLength = 128

// The two entities that a relationship joins, and the rule as it reads from the first one.
export type Connection = {
  entity: string
  other: string
  isSelf: boolean
  type: RelationshipType
}

// The names that each side's entity uses already.
export type TakenNames = { own: string[]; reverse: string[]; isConnected: boolean }

export function isSameName(first: string, second: string) {
  return first.trim().toLowerCase() === second.trim().toLowerCase()
}

// Nothing typed yet is not a name, so it cannot be taken.
export function isTakenName(name: string, taken: string[]) {
  const isTyped = name.trim() !== ''

  return isTyped && taken.some((other) => isSameName(name, other))
}

export function freeName(suggested: string, taken: string[]) {
  let name = suggested
  for (let number = 2; isTakenName(name, taken); number += 1) {
    const suffix = ` ${number}`
    name = `${suggested.slice(0, maxLength - suffix.length)}${suffix}`
  }

  return name
}

// The other entity's name, plural on a side that sees many. To itself there is none to offer.
export function suggestedNames({ entity, other, isSelf, type }: Connection, taken: TakenNames) {
  if (isSelf) {
    return { name: '', reverseName: '' }
  }

  const own = type === 'OneToMany' ? pluralName(other) : other
  const reverse = type === 'ManyToOne' ? pluralName(entity) : entity

  return {
    // A second relationship of the same two needs a name that tells them apart.
    name: taken.isConnected ? '' : freeName(own, taken.own),
    reverseName: freeName(reverse, taken.reverse),
  }
}

// What stands above the two names.
export function sideTitles({ entity, other, isSelf, type }: Connection): [string, string] {
  if (isSelf === false) {
    return [`On ${entity} it is called`, `On ${other} it is called`]
  }

  const thing = lowerName(entity)
  if (type === 'OneToOne') {
    return [`What do you call the first ${thing}?`, `What do you call the other ${thing}?`]
  }

  const one = `What do you call the one ${thing}?`
  const many = `What do you call the many ${pluralName(thing)}?`

  return type === 'ManyToOne' ? [one, many] : [many, one]
}

export function listOf(names: string[]) {
  const last = names.at(-1) ?? ''

  return names.length > 1 ? `${names.slice(0, -1).join(', ')} and ${last}` : last
}
