import { toast } from 'sonner'

import type { Notifier } from './notifier'

// The words are the id, so that a repeated failure updates its toast instead of adding one.
function options(title: string, detail?: string) {
  return { id: `${title} ${detail ?? ''}`, description: detail }
}

export const toastNotifier: Notifier = {
  error: (title, detail) => void toast.error(title, options(title, detail)),
  success: (title, detail) => void toast.success(title, options(title, detail)),
}
