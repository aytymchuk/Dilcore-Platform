// The rules of SchemaNameGenerator in Blueprints.Domain, so that the name shows while it is typed.
// The API stays the one that decides.
const maxLength = 64
const reserved = [
  'id',
  'etag',
  'createdat',
  'updatedat',
  'isdeleted',
  'tenantid',
  'schemaname',
  'type',
]

// The API does not take characters beyond the first 65 536 for letters.
const beyondBasic = /[\u{10000}-\u{10ffff}]/gu
const otherLetterOrDigit = /(?![a-zA-Z0-9])[\p{L}\p{Nd}]/u
const separators = /[^a-zA-Z0-9]+/

function hasOtherLetters(name: string) {
  return otherLetterOrDigit.test(name.normalize('NFC').replace(beyondBasic, ' '))
}

function toCamelCase([first, ...others]: string[]) {
  const capitalized = others.map((word) => word[0].toUpperCase() + word.slice(1).toLowerCase())

  return first.toLowerCase() + capitalized.join('')
}

// Null when there is none to make. Nothing is converted from other alphabets or accented letters.
export function generateSchemaName(name: string) {
  const words = name.split(separators).filter((word) => word !== '')
  if (words.length === 0 || hasOtherLetters(name)) {
    return null
  }

  return toCamelCase(words)
}

// The rules of RelationshipSchemaNames in Blueprints.Domain: Id for one related record, Ids for many,
// with a number before the suffix.
export function relationshipSchemaName(name: string, isMany: boolean, number?: number) {
  const suffix = `${number ?? ''}${isMany ? 'Ids' : 'Id'}`
  const stem = name.replace(/(?<=.)Ids?$/, '')

  return `${stem.slice(0, maxLength - suffix.length)}${suffix}`
}

export function isReservedSchemaName(value: string) {
  return reserved.includes(value.toLowerCase())
}

export function isSchemaName(value: string) {
  const isFormed = /^[a-z][a-zA-Z0-9]*$/.test(value) && value.length <= maxLength

  return isFormed && isReservedSchemaName(value) === false
}

// What to say about a typed schema name that cannot be used.
export function schemaNameError(value: string) {
  if (isSchemaName(value)) {
    return undefined
  }

  return value === ''
    ? 'Schema name is required.'
    : 'Start with a small letter and use only English letters and digits, up to 64. Words such as id and type are taken.'
}

export const noSchemaNameHint =
  'We cannot make one from this name. Type one, in English letters and digits.'
