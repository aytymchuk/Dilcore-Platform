import { ChevronDown, LayoutGrid } from 'lucide-react'
import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/shared/ui/dropdown-menu'

import { SwitcherItems } from './SwitcherItems'

export function TenantSwitcher({ tenant, label }: { tenant: string; label: string }) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button
          variant="ghost"
          className="min-w-0 shrink"
          aria-label={`${label}, switch workspace`}
        >
          <span className="truncate" title={label}>
            {label}
          </span>
          <ChevronDown />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="w-64">
        <div className="max-h-64 overflow-y-auto">
          <SwitcherItems current={tenant} />
        </div>
        <DropdownMenuSeparator />
        <DropdownMenuItem asChild>
          <Link to="/">
            <LayoutGrid />
            All workspaces
          </Link>
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
