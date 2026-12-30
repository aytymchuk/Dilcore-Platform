import { validateEntityTexts } from '@/shared/blueprints/entityTexts'
import { schemaNameError } from '@/shared/blueprints/schemaName'
import type { FieldErrors } from '@/shared/forms/fieldErrors'
import type { AppError } from '@/shared/result/result'

import { type Holder, inheritedRelationshipError } from './inherited'
import { isSameName, isTakenName } from './relationshipNames'
import { refusalFields } from './relationships'

// What is typed about the two sides.
export type SideValues = {
  name: string
  description: string
  reverseName: string
  reverseDescription: string
}

export type SideKey = keyof SideValues | 'schemaName' | 'reverseSchemaName'

export const sideKeys = {
  own: { name: 'name', description: 'description', schemaName: 'schemaName' },
  reverse: {
    name: 'reverseName',
    description: 'reverseDescription',
    schemaName: 'reverseSchemaName',
  },
} as const

export type Side = keyof typeof sideKeys

// The two entities, and the names that each of them uses already.
export type Names = {
  entity: string
  other: string
  own: string[]
  // The bases of this entity, whose relationship names it cannot use either.
  bases: Holder[]
  // Left out to itself, where both names belong to this entity.
  reverse?: string[]
  // The bases of the other entity.
  reverseBases?: Holder[]
}

// A relationship's name and description have the limits of an entity's.
function textsOf(values: SideValues, side: Side) {
  const keys = sideKeys[side]
  const { value, errors } = validateEntityTexts({
    name: values[keys.name],
    description: values[keys.description],
  })

  return {
    value: { [keys.name]: value.name, [keys.description]: value.description },
    errors: {
      ...(errors.name && { [keys.name]: errors.name }),
      ...(errors.description && { [keys.description]: errors.description }),
    } as FieldErrors,
  }
}

export function checkTexts(values: SideValues) {
  const own = textsOf(values, 'own')
  const reverse = textsOf(values, 'reverse')

  return {
    value: { ...values, ...own.value, ...reverse.value } as SideValues,
    errors: { ...own.errors, ...reverse.errors },
  }
}

export function takenMessage(entity: string, name: string) {
  return `${entity} already has a relationship called ${name.trim()}. Choose another name.`
}

// An entity and the names that are not free on it.
type Owner = { entity: string; names: string[]; bases: Holder[] }

function takenError(name: string, { entity, names, bases }: Owner) {
  return isTakenName(name, names)
    ? takenMessage(entity, name)
    : inheritedRelationshipError(name, bases)
}

// Who holds the names that the two sides cannot use.
function holdersOf(values: SideValues, names: Names) {
  const { entity, other, own, bases, reverse, reverseBases = [] } = names
  const holder = { entity, names: own, bases }
  const reverseHolder = reverse
    ? { entity: other, names: reverse, bases: reverseBases }
    : { entity, names: [...own, values.name], bases }

  return { name: holder, reverseName: reverseHolder }
}

// Only a name that differs from the saved one is checked, as the API does.
export function takenErrors(values: SideValues, names: Names, saved?: SideValues): FieldErrors {
  const holders = holdersOf(values, names)

  return Object.fromEntries(
    (['name', 'reverseName'] as const).flatMap((key) => {
      const isChanged = saved === undefined || isSameName(saved[key], values[key]) === false
      const message = isChanged ? takenError(values[key], holders[key]) : undefined

      return message ? [[key, [message]]] : []
    }),
  )
}

export function schemaErrors(schemaNames: Partial<Record<SideKey, string>>): FieldErrors {
  return Object.fromEntries(
    Object.entries(schemaNames).flatMap(([key, value]) => {
      const message = schemaNameError(value)

      return message ? [[key, [message]]] : []
    }),
  )
}

const retiredMessage = 'This schema name was used by a removed relationship. Type another one.'

// What the API refused about a name or a schema name, at the input that it belongs to. For a taken
// name its own words are shown, which say who has it, such as an entity that is based on this one.
export function refusalErrors(errors: AppError[]): FieldErrors {
  return Object.fromEntries(
    errors.flatMap(({ code, message }) => {
      const field = refusalFields[code as keyof typeof refusalFields]
      const isRetired = field === 'schemaName' || field === 'reverseSchemaName'

      return field ? [[field, [isRetired ? retiredMessage : message]]] : []
    }),
  )
}
