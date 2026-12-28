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

// A fake server with a signed-in, registered user, for tests of the whole app.
export const signedInFetch: typeof fetch = async (input) =>
  Response.json(String(input).startsWith('/bff/') ? sessionBody : profileBody)
