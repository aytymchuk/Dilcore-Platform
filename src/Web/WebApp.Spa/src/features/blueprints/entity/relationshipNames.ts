import { lowerName, pluralName, type RelationshipType, withArticle } from './relationshipSentences'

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

// The two entities of a many to many, which need no type: each pair gets a record in between.
export type Pair = Pick<Connection, 'entity' | 'other' | 'isSelf'>

function capitalized(text: string) {
  return text.charAt(0).toUpperCase() + text.slice(1)
}

// The name to suggest for the entity in between, such as "Order product".
export function betweenName({ entity, other, isSelf }: Pair, taken: string[]) {
  return freeName(`${entity} ${isSelf ? 'link' : lowerName(other)}`, taken)
}

// The names of the four sides: on this entity, on the one in between for each, and on the other.
export function manyNames({ entity, other, isSelf }: Pair, taken: TakenNames) {
  if (isSelf) {
    return { ownSide: '', first: '', second: '', otherSide: '' }
  }

  return {
    // A second relationship of the same two needs a name that tells them apart.
    ownSide: taken.isConnected ? '' : freeName(pluralName(other), taken.own),
    first: entity,
    second: freeName(other, [entity]),
    otherSide: freeName(pluralName(entity), taken.reverse),
  }
}

// What stands above the four names, in the order of manyNames.
export function manyTitles({ entity, other, isSelf }: Pair, between: string) {
  if (isSelf) {
    const things = pluralName(lowerName(entity))

    return [
      `On ${entity}, the ${things} it has are called`,
      `On ${between}, the first ${lowerName(entity)} is called`,
      `On ${between}, the other ${lowerName(entity)} is called`,
      `On ${entity}, the ${things} that have it are called`,
    ]
  }

  return [
    `On ${entity} it is called`,
    `On ${between}, the ${lowerName(entity)} is called`,
    `On ${between}, the ${lowerName(other)} is called`,
    `On ${other} it is called`,
  ]
}

// Why there has to be an entity in between, and what each of its records is.
export function manyExplanation({ entity, other, isSelf }: Pair, between: string) {
  const [one, another] = [lowerName(entity), lowerName(other)]
  const isUnnamed = between.trim() === ''
  const subject = isUnnamed ? 'Each of its records' : `Each ${lowerName(between)}`
  const each = `${subject} belongs to one ${one} and one`
  if (isSelf) {
    const many = `many other ${pluralName(one)}`
    const why = `${capitalized(withArticle(one))} can have ${many} and can be listed by ${many}`

    return { why: `${why}, so something has to hold each pair.`, after: `${each} other ${one}.` }
  }

  const has = `${capitalized(withArticle(one))} can have many ${pluralName(another)}`
  const isIn = `${withArticle(another)} can be in many ${pluralName(one)}`

  return {
    why: `${has} and ${isIn}, so something has to hold each pair.`,
    after: `${each} ${another}.`,
  }
}

export function listOf(names: string[]) {
  const last = names.at(-1) ?? ''

  return names.length > 1 ? `${names.slice(0, -1).join(', ')} and ${last}` : last
}
