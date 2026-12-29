# Test Case: [TC-E2E-010] Unauthenticated Access

- **Page**: /register | **Category**: negative | **Priority**: P0

## Preconditions

- User NOT logged in (no Clerk session)
- Incognito browser window

## Steps

1. Navigate directly to /register (or http://localhost:5200/register if testing locally)
2. Observe behavior

## Expected Results

- Redirect to Clerk login page
- After Clerk login, return to /register
- Registration form shown if new user
- Or redirect to home if existing user

## Security Check

- No registration form visible without authentication
- Cannot submit registration without valid Clerk token

## Status

[ ] Not Tested