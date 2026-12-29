export const sessionBody = {
  name: 'Ada Lovelace',
  email: 'ada@example.com',
  firstName: 'Ada',
  lastName: 'Lovelace',
}

export const profileBody = {
  id: '0198f000-0000-7000-8000-000000000001',
  email: 'ada@example.com',
  firstName: 'Ada',
  lastName: 'Lovelace',
  registeredAt: '2026-01-01T00:00:00Z',
}

export const tenantsBody = [
  { name: 'Acme Corp', systemName: 'acme', description: 'Rockets and anvils.' },
  { name: 'Beta Labs', systemName: 'beta', description: null },
]

// Like the BFF, which takes the workspace from the address.
function workspace(systemName: string) {
  const found = tenantsBody.find((tenant) => tenant.systemName === systemName)

  return found
    ? Response.json(found)
    : Response.json({ errorCode: 'TENANT_NOT_RESOLVED' }, { status: 400 })
}

function workspaceAnswer(path: string) {
  const [, systemName, below] = /^\/bff\/workspaces\/([^/]+)(\/permissions)?$/.exec(path) ?? []
  if (below) {
    return Response.json({ tenant: systemName, permissions: ['workspace.admin.access'] })
  }

  return workspace(systemName ?? '')
}

// A fake server with a signed-in, registered user, for tests of the whole app.
export const signedInFetch: typeof fetch = async (input) => {
  const path = String(input)
  if (path === '/bff/workspaces') {
    return Response.json(tenantsBody)
  }

  if (path.startsWith('/bff/workspaces/')) {
    return workspaceAnswer(path)
  }

  return Response.json(path === '/bff/session' ? sessionBody : profileBody)
}
