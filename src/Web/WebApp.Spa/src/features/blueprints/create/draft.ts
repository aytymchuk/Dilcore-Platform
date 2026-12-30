import { validateEntityTexts } from '@/shared/blueprints/entityTexts'
import { generateSchemaName, isSchemaName, schemaNameError } from '@/shared/blueprints/schemaName'
import type { FieldErrors } from '@/shared/forms/fieldErrors'

export type Draft = {
  name: string
  // What the person typed in place of the generated schema name.
  schemaName: string
  description: string
  // The id of an entity, or nothing.
  basedOn: string
  baseOnly: '' | 'yes'
}

export const emptyDraft: Draft = {
  name: '',
  schemaName: '',
  description: '',
  basedOn: '',
  baseOnly: '',
}

// The schema name has to be typed when the person chose to, or none can be made from the name.
export function needsSchemaName({ name, schemaName }: Draft, isEditing: boolean) {
  const hasNoneToMake = name.trim() !== '' && isSchemaName(generateSchemaName(name) ?? '') === false

  return isEditing || schemaName !== '' || hasNoneToMake
}

function schemaNameErrors(draft: Draft, isEditing: boolean): FieldErrors {
  const message = needsSchemaName(draft, isEditing) ? schemaNameError(draft.schemaName) : undefined

  return message ? { schemaName: [message] } : {}
}

export function checkDraft(draft: Draft, isEditing: boolean) {
  const { value, errors } = validateEntityTexts(draft)

  return {
    value: { ...draft, ...value },
    errors: { ...errors, ...schemaNameErrors(draft, isEditing) },
  }
}
