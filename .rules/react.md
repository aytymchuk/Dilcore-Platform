# React app

Applies to `src/Web/WebApp.Spa`.

## Refused access

A 403 is shown in place by the shared code, never by a redirect or a separate page.

- Show loaded data with `QueryState`. A refused query shows the access denied state where the data would be.
- A refused command shows the "Access denied" toast. Keep the form or popup open with what was typed.
- Features do not handle 403 themselves. Code that reads a query without `QueryState` checks `isRefused` first, so that data loaded before the refusal is not shown.
- A handler may turn a 403 into a value when it means something else, such as a workspace that is not available.

The states and messages are described in [DESIGN.md](../docs/design-system/DESIGN.md).