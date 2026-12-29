// A mouse or trackpad. On a touch screen, a focused field would open the keyboard over the page.
export function hasFinePointer() {
  return window.matchMedia('(pointer: fine)').matches
}
