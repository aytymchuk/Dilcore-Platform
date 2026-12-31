# Loading and forms

Applies to the React app, `src/Web/WebApp.Spa`. A feature gets this behaviour from the shared parts; it does not write it again. [src/Web/README.md](../src/Web/README.md) shows how to use them.

## What shows while something loads

| Waiting for | Show | Use |
|---|---|---|
| The app, or a workspace, before any page can be shown | The full-screen loader | `loading={renderScreenLoading}` on `QueryState` |
| The first page after the app is opened or reloaded | The full-screen loader, until its content is there | `QueryState` |
| Content inside a page, after that | Placeholders in the content area | `QueryState` |
| A change the user asked for | A spinning circle in the button | `LoadingButton` |

- When something cannot be opened, the error takes the loader's place, with a title that names it (`errorTitle` on `QueryState`).
- There is one full-screen loader, owned by `LoaderProvider`. Do not draw another, and do not use it for a page inside a workspace once the app has opened.
- The loader in `index.html` is a copy for the time before the code arrives. Change it together with `FullScreenLoader`.

## Forms and buttons that change data

- Send with `useSendCommand`, never with `useRequestCommand` alone. It sends once at a time, confirms success with a toast, and offers Cancel after 4 seconds.
- A form is a `LockableForm`. Its submit button is a `LoadingButton` in `actions`. A popup sets `isLocked` on `DialogContent`.
- Every form has a title and an intro. It gets them from the shared header, through `title` and `intro` on `LockableForm`, in a popup and on a page. Do not add a heading or `DialogTitle` of your own. [DESIGN.md](../docs/design-system/DESIGN.md) says what an intro says.
- Offer `CancelButton` while `canCancel` is true. A Cancel that is always there is disabled while sending until then.
- On success a popup closes. A form that is a page of its own stays open with the saved values.
- A toast has a title that says what happened, and a detail below it when there is more to say. Give a command a `failureTitle`.
- While Cancel is offered, the form also says that the server is waking up and what may still happen (`isSlow` and `ifCancelled` on `LockableForm`).
- On failure the mediator shows the toast, and the form stays as it was typed. Errors about one field show next to it.

## Accessibility

- Text says what is happening, not the movement alone. Nothing moves when reduced motion is on.
- A locked form keeps the focus inside it and gives it back when it is unlocked.