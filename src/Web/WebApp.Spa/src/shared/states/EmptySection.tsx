import { Plus } from 'lucide-react'

import { Button } from '@/shared/ui/button'

type Props = {
  text: string
  // Left out for a person who may not add anything.
  action?: { label: string; onClick: () => void }
}

// An empty part of a page that has other content: one line and a button, without a picture.
export function EmptySection({ text, action }: Props) {
  return (
    <div className="flex flex-wrap items-center gap-3 border-y py-4">
      <p className="flex-1 basis-64 wrap-anywhere text-muted-foreground">{text}</p>
      {action && (
        <Button variant="outline" onClick={action.onClick}>
          <Plus />
          {action.label}
        </Button>
      )}
    </div>
  )
}
