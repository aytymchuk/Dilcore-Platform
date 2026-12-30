# React app

Applies to `src/Web/WebApp.Spa`.

## Refused access

A 403 is shown in place by the shared code, never by a redirect or a separate page.

- Show loaded data with `QueryState`. A refused query shows the access denied state where the data would be.
- A refused command shows the "Access denied" toast. Keep the form or popup open with what was typed.
- Features do not handle 403 themselves. Code that reads a query without `QueryState` checks `isRefused` first, so that data loaded before the refusal is not shown.
- A handler may turn a 403 into a value when it means something else, such as a workspace that is not available.

The states and messages are described in [DESIGN.md](../docs/design-system/DESIGN.md).

## Empty lists

A page or part with nothing in it gets its empty state from `shared/states`, and gives only the texts and the first step.

| Case | Use |
|---|---|
| A page whose list is empty | `empty` on `QueryState`, showing a `FirstStep` with the step as its child. A form goes in `FirstStepArea` instead, because it has its own title and intro |
| A person who may not create anything | `FirstStep` without a child |
| A section that is all a record's page shows under its title, such as the fields of an entity | `FirstStep` with `isSection`, and its one button as `action` |
| A search or filter without a result | `NoMatch` |
| An empty part of a page that has other content | `EmptySection` |

Do not check the length of a list beside `QueryState`: `empty` also keeps a list kept from before from showing the first step while it is asked for again. The first field of a first step is focused only when `hasFinePointer()` says so, and through `useStartFocus`: `autoFocus` does nothing under the full-screen loader.

The rules for the texts and the layout are in [DESIGN.md](../docs/design-system/DESIGN.md#empty-pages).