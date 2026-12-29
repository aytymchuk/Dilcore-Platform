import type { ReactNode } from 'react'

import { Tooltip, TooltipContent, TooltipTrigger } from '@/shared/ui/tooltip'

type Props = {
  label: string
  // Held open or shut by the caller, so that a flyout can put it away.
  isOpen?: boolean
  onOpenChange?: (isOpen: boolean) => void
  children: ReactNode
}

// Names an icon. The icon has the same accessible name, so the text is not also its description.
export function IconTooltip({ label, isOpen, onOpenChange, children }: Props) {
  return (
    <Tooltip open={isOpen} onOpenChange={onOpenChange}>
      <TooltipTrigger asChild aria-describedby={undefined}>
        {children}
      </TooltipTrigger>
      <TooltipContent side="right">{label}</TooltipContent>
    </Tooltip>
  )
}
