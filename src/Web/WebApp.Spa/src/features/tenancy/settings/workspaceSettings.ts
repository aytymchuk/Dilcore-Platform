import { z } from 'zod'

import { RequestError } from '@/shared/data/RequestError'
import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineCommand, defineQuery } from '@/shared/mediator/requestType'
import type { AppError } from '@/shared/result/result'
import { workspacePath } from '@/shared/tenancy/workspacePath'
import type { WorkspaceTexts } from '@/shared/tenancy/workspaceTexts'

const settingsSchema = z.object({
  name: z.string(),
  systemName: z.string(),
  description: z.string().nullish(),
  // Text, because it has more digits than a number in the browser can hold.
  eTag: z.string(),
})

export type WorkspaceSettings = z.infer<typeof settingsSchema>

// `workspace` says where the change goes. It is not part of what is sent.
export type WorkspaceChange = WorkspaceTexts & { eTag: string; workspace: string }

// Someone else saved after the version that the change is based on.
function isOutdatedError({ status }: AppError) {
  return status === 409
}

export function isOutdated(error: Error | null) {
  return error instanceof RequestError && error.errors.some(isOutdatedError)
}

// The settings of the workspace asked about.
export const getWorkspaceSettings = defineQuery<string, WorkspaceSettings>(
  'tenancy/getWorkspaceSettings',
)

export const updateWorkspace = defineCommand<WorkspaceChange, WorkspaceSettings>(
  'tenancy/updateWorkspace',
  {
    showsFieldErrors: true,
    failureTitle: 'Changes were not saved',
    isShownByForm: isOutdatedError,
  },
)

export function registerWorkspaceSettings(mediator: Mediator, { bff }: { bff: ApiClient }) {
  mediator.register(getWorkspaceSettings, (workspace, signal) =>
    bff.get(workspacePath(workspace), settingsSchema, signal),
  )
  mediator.register(updateWorkspace, ({ workspace, ...change }, signal) =>
    bff.put(workspacePath(workspace), change, settingsSchema, signal),
  )
}
