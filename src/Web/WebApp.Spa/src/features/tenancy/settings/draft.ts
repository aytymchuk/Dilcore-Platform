import type { WorkspaceTexts } from '@/shared/tenancy/workspaceTexts'

import type { WorkspaceSettings } from './workspaceSettings'

// What was typed, and the version of the workspace that it was typed over.
export type Draft = { base: WorkspaceSettings; values: WorkspaceTexts }

export const fields = ['name', 'description'] as const

export function textsOf({ name, description }: WorkspaceSettings): WorkspaceTexts {
  return { name, description: description ?? '' }
}

export function differs(first: WorkspaceTexts, second: WorkspaceTexts) {
  return fields.some((field) => first[field] !== second[field])
}

// A draft with nothing typed follows the latest version. One with changes keeps its own, so that
// saving it over someone else's change is refused.
export function currentDraft(held: Draft | null, latest: WorkspaceSettings): Draft {
  if (held && differs(held.values, textsOf(held.base))) {
    return held
  }

  return { base: latest, values: textsOf(latest) }
}

// Keeps the fields that were changed and takes the others from the latest version.
export function rebase({ base, values }: Draft, latest: WorkspaceSettings): Draft {
  const before = textsOf(base)
  const now = textsOf(latest)
  const keep = (field: keyof WorkspaceTexts) =>
    values[field] === before[field] ? now[field] : values[field]

  return { base: latest, values: { name: keep('name'), description: keep('description') } }
}
