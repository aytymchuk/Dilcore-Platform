// Where the BFF keeps a workspace. The name comes from the address, so it is encoded.
export function workspacePath(systemName: string) {
  return `/workspaces/${encodeURIComponent(systemName)}`
}
