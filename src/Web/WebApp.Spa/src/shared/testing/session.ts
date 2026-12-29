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

// Like the API, which finds the tenant by the `x-tenant` header.
function currentTenant(init: RequestInit | undefined) {
  const asked = new Headers(init?.headers).get('x-tenant')
  const found = tenantsBody.find(({ systemName }) => systemName === asked)

  return found
    ? Response.json(found)
    : Response.json({ errorCode: 'TENANT_NOT_RESOLVED' }, { status: 400 })
}

// A fake server with a signed-in, registered user, for tests of the whole app.
export const signedInFetch: typeof fetch = async (input, init) => {
  const path = String(input)
  if (path === '/api/tenants') {
    return Response.json(tenantsBody)
  }

  if (path === '/api/tenants/current') {
    return currentTenant(init)
  }

  if (path === '/api/users/me/permissions') {
    const tenant = new Headers(init?.headers).get('x-tenant')

    return Response.json({ tenant, permissions: ['workspace.admin.access'] })
  }

  return Response.json(path.startsWith('/bff/') ? sessionBody : profileBody)
}
