import { LogOut, Moon, Sun } from 'lucide-react'

import { useTheme } from '@/shared/theme/themeContext'
import { Button } from '@/shared/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/shared/ui/dropdown-menu'

function ThemeItem() {
  const { theme, toggle } = useTheme()
  const Icon = theme === 'dark' ? Sun : Moon

  return (
    <DropdownMenuItem onSelect={toggle}>
      <Icon />
      {theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'}
    </DropdownMenuItem>
  )
}

export function UserMenu({ name, email }: { name: string; email: string }) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button size="icon" className="rounded-full" aria-label="User menu">
          {name.trim().charAt(0).toUpperCase()}
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="max-w-72">
        <DropdownMenuLabel>
          <span className="block truncate">{name}</span>
          <span className="block truncate text-xs font-normal text-muted-foreground">{email}</span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <ThemeItem />
        <DropdownMenuItem asChild>
          <a href="/bff/logout">
            <LogOut />
            Sign out
          </a>
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
