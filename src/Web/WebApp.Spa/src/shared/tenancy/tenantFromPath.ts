// Tenant pages live under /workspaces/{tenant}, as in the Blazor app.
const workspacePath = /^\/workspaces\/([^/]+)/i

export function tenantFromPath(path: string): string | undefined {
  return workspacePath.exec(path)?.[1]
}
