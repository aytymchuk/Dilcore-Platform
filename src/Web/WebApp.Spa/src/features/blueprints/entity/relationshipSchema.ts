import { z } from 'zod'

import { relationshipTypes } from './relationshipSentences'

export const relationshipSchema = z.object({
  schemaName: z.string(),
  // How it reads from this entity.
  type: z.enum(relationshipTypes),
  entityId: z.string(),
  // Missing when the other entity cannot be read.
  entityName: z.string().nullish(),
  // What this entity calls it.
  name: z.string().nullish(),
  description: z.string().nullish(),
  // What the other entity calls it. Missing when that side was never saved.
  reverseSchemaName: z.string().nullish(),
  reverseName: z.string().nullish(),
  reverseDescription: z.string().nullish(),
})
