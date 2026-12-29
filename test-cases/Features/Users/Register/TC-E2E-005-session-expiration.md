# Test Case: [TC-E2E-005] Session Expiration During Registration

- **Page**: /register | **Category**: edge-cases | **Priority**: P2

## Preconditions

- User on /register page with form filled
- Clerk token about to expire
- Clerk session cannot be refreshed (for example, it was revoked)

## Steps

1. Fill registration form completely
2. Wait for Clerk token to expire (or simulate)
3. Click "COMPLETE REGISTRATION"

## Expected Results

- API returns 401 Unauthorized
- User redirected to Clerk login
- After re-login, user returns to /register
- Form data may be lost (acceptable)

## Technical Considerations

- Token refresh should be attempted first
- If refresh fails, redirect to login
- Consider preserving form state in localStorage

## Status

[ ] Not Tested