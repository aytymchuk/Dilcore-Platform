import { z } from 'zod'

import { validate } from '@/shared/forms/fieldErrors'

// The limits and rules of TenantTextRules in Tenancy.Contracts.
const minNameLength = 2
const maxNameLength = 100
const maxDescriptionLength = 500

const textsSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, { error: 'Name is required.', abort: true })
    .min(minNameLength, `Name must be at least ${minNameLength} characters.`)
    .max(maxNameLength, `Name cannot be longer than ${maxNameLength} characters.`)
    .regex(/[a-zA-Z0-9]/, 'Name needs at least one letter (a–z) or digit.'),
  description: z
    .string()
    .trim()
    .max(
      maxDescriptionLength,
      `Description cannot be longer than ${maxDescriptionLength} characters.`,
    ),
})

export type WorkspaceTexts = z.infer<typeof textsSchema>

export function validateWorkspaceTexts(input: WorkspaceTexts) {
  return validate(textsSchema, input)
}
