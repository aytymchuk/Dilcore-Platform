import { ScreenLoading } from './ScreenLoading'

// For QueryState: the full-screen loader in place of the placeholders.
export function renderScreenLoading(onCancel?: () => void, title?: string) {
  return <ScreenLoading title={title} onCancel={onCancel} />
}
