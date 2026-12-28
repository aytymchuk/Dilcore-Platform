// Back from the sign-in page can restore the page as it was, still waiting for the sign-in and
// with nothing left to start one. A reload starts from the current session.
export function reloadWhenRestored(page: EventTarget, reload: () => void) {
  page.addEventListener('pageshow', (event) => {
    if ((event as PageTransitionEvent).persisted) {
      reload()
    }
  })
}
