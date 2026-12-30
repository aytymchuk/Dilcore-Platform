import { toast } from 'sonner'

import type { Notifier, ToastAction } from './notifier'

// A toast with a button stays long enough to be read and pressed.
const actionDuration = 10_000

// The words are the id, so that a repeated failure updates its toast instead of adding one.
function options(title: string, detail?: string) {
  return { id: `${title} ${detail ?? ''}`, description: detail }
}

function actionOptions(action?: ToastAction) {
  return action && { action, duration: actionDuration }
}

export const toastNotifier: Notifier = {
  error: (title, detail) => void toast.error(title, options(title, detail)),
  success: (title, detail, action) =>
    void toast.success(title, { ...options(title, detail), ...actionOptions(action) }),
}
