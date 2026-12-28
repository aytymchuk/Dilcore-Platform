import { toast } from 'sonner'

import type { Notifier } from './notifier'

// The message is the id, so that a repeated failure updates its toast instead of adding one.
export const toastNotifier: Notifier = {
  error: (message) => void toast.error(message, { id: message }),
  success: (message) => void toast.success(message, { id: message }),
}
