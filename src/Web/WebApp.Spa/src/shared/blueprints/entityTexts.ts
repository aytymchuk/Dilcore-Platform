import { z } from 'zod'

import { validate } from '@/shared/forms/fieldErrors'

// The limits of the entity validators in Blueprints.Contracts.
const textsSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, { error: 'Name is required.', abort: true })
    .min(2, 'Name must be at least 2 characters.')
    .max(128, 'Name cannot be longer than 128 characters.')
    .regex(/[\p{L}\p{Nd}]/u, 'Name needs at least one letter or digit.'),
  description: z.string().trim().max(200, 'Description cannot be longer than 200 characters.'),
})

export type EntityTexts = z.infer<typeof textsSchema>

export function validateEntityTexts(input: EntityTexts) {
  return validate(textsSchema, input)
}
