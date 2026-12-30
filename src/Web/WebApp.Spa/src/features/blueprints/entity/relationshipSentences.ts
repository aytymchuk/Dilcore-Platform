import pluralize from 'pluralize'

export const relationshipTypes = ['ManyToOne', 'OneToMany', 'OneToOne'] as const

export type RelationshipType = (typeof relationshipTypes)[number]

// The other entity is kept apart, so that it can be a link.
export type Sentence = { lead: string; noun: string }

const verbs: Record<RelationshipType, string> = {
  ManyToOne: 'belongs to one',
  OneToMany: 'can have many',
  OneToOne: 'has one',
}

// The same rule, seen from the other end.
const inverse: Record<RelationshipType, RelationshipType> = {
  ManyToOne: 'OneToMany',
  OneToMany: 'ManyToOne',
  OneToOne: 'OneToOne',
}

// Words such as VAT and iPhone keep their capitals.
function lowerWord(word: string) {
  const hasFurtherCapitals = /\p{Lu}/u.test(word.slice(1))

  return hasFurtherCapitals ? word : word.toLowerCase()
}

export function lowerName(name: string) {
  return name.trim().split(/\s+/).map(lowerWord).join(' ')
}

// Only the last word takes the plural, so that the others keep their letters.
export function pluralName(name: string) {
  const words = name.trim().split(/\s+/)
  const last = words.pop() as string
  const isShortened = /^\p{Lu}{2,}$/u.test(last)

  return [...words, isShortened ? `${last}s` : pluralize(last)].join(' ')
}

// A "u" that sounds like "you", as in user and unit, but not as in uninvited.
const soundsLikeYou = /^(?:us[aeiou]|uni(?![mn])|util)/i

export function withArticle(word: string) {
  const takesAn = /^[aeiou]/i.test(word) && soundsLikeYou.test(word) === false

  return takesAn ? `an ${word}` : `a ${word}`
}

// How `type` reads from `subject`: "Each order belongs to one customer".
export function sentenceOf(
  type: RelationshipType,
  subject: string,
  other: string,
  isSelf: boolean,
): Sentence {
  const verb = isSelf ? `${verbs[type]} other` : verbs[type]
  const noun = lowerName(other)

  return {
    lead: `Each ${lowerName(subject)} ${verb}`,
    noun: type === 'OneToMany' ? pluralName(noun) : noun,
  }
}

export function textOf({ lead, noun }: Sentence) {
  return `${lead} ${noun}`
}

export function bothSentences(
  type: RelationshipType,
  entity: string,
  other: string,
  isSelf: boolean,
): [Sentence, Sentence] {
  return [sentenceOf(type, entity, other, isSelf), sentenceOf(inverse[type], other, entity, isSelf)]
}

// To itself, "can have many others" is "belongs to one other" read from the other end.
export function rulesFor(isSelf: boolean): RelationshipType[] {
  return relationshipTypes.filter((type) => isSelf === false || type !== 'OneToMany')
}
