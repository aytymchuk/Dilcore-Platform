import { validateEntityTexts } from '@/shared/blueprints/entityTexts'
import type { FieldErrors } from '@/shared/forms/fieldErrors'

import { generateSchemaName, isSchemaName } from './schemaName'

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
  if (needsSchemaName(draft, isEditing) === false || isSchemaName(draft.schemaName)) {
    return {}
  }

  const message =
    draft.schemaName === ''
      ? 'Schema name is required.'
      : 'Start with a small letter and use only English letters and digits, up to 64. Words such as id and type are taken.'

  return { schemaName: [message] }
}

export function checkDraft(draft: Draft, isEditing: boolean) {
  const { value, errors } = validateEntityTexts(draft)

  return {
    value: { ...draft, ...value },
    errors: { ...errors, ...schemaNameErrors(draft, isEditing) },
  }
}
