import pluralize from 'pluralize'

export const relationshipTypes = ['ManyToOne', 'OneToMany', 'OneToOne'] as const

export type RelationshipType = (typeof relationshipTypes)[number]

// What can be chosen. Many to many is no type of the API: it is made with an entity in between.
export type RuleChoice = RelationshipType | 'ManyToMany'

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

const phraseVerbs: Record<RelationshipType, string> = {
  ManyToOne: 'belongs to one',
  OneToMany: 'has many',
  OneToOne: 'has one',
}

// The short form that stands on a line of the diagram: "has many products".
export function phraseOf(type: RelationshipType, other: string, isSelf: boolean) {
  const noun = lowerName(other)
  const verb = isSelf ? `${phraseVerbs[type]} other` : phraseVerbs[type]

  return `${verb} ${type === 'OneToMany' ? pluralName(noun) : noun}`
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

function manyToManyTexts(entity: string, other: string, isSelf: boolean): [string, string] {
  const { lead, noun } = sentenceOf('OneToMany', entity, other, isSelf)
  const verb = isSelf ? 'can be listed by many other' : 'can be in many'
  const reverse = `Each ${lowerName(other)} ${verb} ${pluralName(lowerName(entity))}`

  return [`${lead} ${noun}, and the other way round`, reverse]
}

// The rule as it reads from this entity, and from the other one.
export function choiceTexts(
  choice: RuleChoice,
  entity: string,
  other: string,
  isSelf: boolean,
): [string, string] {
  if (choice === 'ManyToMany') {
    return manyToManyTexts(entity, other, isSelf)
  }

  const [forward, reverse] = bothSentences(choice, entity, other, isSelf).map(textOf)

  return [forward, reverse]
}

// To itself, "can have many others" is "belongs to one other" read from the other end.
export function rulesFor(isSelf: boolean): RuleChoice[] {
  const types = relationshipTypes.filter((type) => isSelf === false || type !== 'OneToMany')

  return [...types, 'ManyToMany']
}
