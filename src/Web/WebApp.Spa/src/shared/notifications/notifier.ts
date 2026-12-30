// A button on a toast, for what one may want to do next.
export type ToastAction = { label: string; onClick: () => void }

// The title says what happened; the detail, when there is one, says more about it.
export type Notifier = {
  error(title: string, detail?: string): void
  success(title: string, detail?: string, action?: ToastAction): void
}
