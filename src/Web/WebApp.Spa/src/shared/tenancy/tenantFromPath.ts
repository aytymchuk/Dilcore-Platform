// Tenant pages live under /workspaces/{tenant}, as in the Blazor app.
const workspacePath = /^\/workspaces\/([^/]+)/i

// Decoded like the router's `tenant` parameter. A malformed escape is kept as it is.
function decodeSegment(segment: string) {
  try {
    return decodeURIComponent(segment)
  } catch {
    return segment
  }
}

export function tenantFromPath(path: string): string | undefined {
  const segment = workspacePath.exec(path)?.[1]

  return segment === undefined ? undefined : decodeSegment(segment)
}
