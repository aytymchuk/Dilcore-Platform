import type { ComponentProps } from 'react'

import { Button } from '@/shared/ui/button'

// Never submits the form it stands in.
export function CancelButton(props: ComponentProps<typeof Button>) {
  return (
    <Button type="button" variant="outline" {...props}>
      Cancel
    </Button>
  )
}
