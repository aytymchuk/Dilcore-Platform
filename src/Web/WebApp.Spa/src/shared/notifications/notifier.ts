// The title says what happened; the detail, when there is one, says more about it.
export type Notifier = {
  error(title: string, detail?: string): void
  success(title: string, detail?: string): void
}
