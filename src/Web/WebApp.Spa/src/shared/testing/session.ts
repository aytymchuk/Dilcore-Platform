// A fake server with a signed-in user, for tests of the whole app.
export const signedInFetch: typeof fetch = async () =>
  Response.json({ name: 'Ada Lovelace', email: 'ada@example.com' })
