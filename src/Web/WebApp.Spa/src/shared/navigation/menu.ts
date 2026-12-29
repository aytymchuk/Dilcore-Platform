import type { LucideIcon } from 'lucide-react'

export type MenuItem = {
  id: string
  label: string
  icon?: LucideIcon
  // The page of the item. An item without one only holds other items.
  to?: string
  // Set when addresses below `to` are not part of this item.
  end?: boolean
  items?: MenuItem[]
}

// The collapsed menu shows only icons, so a top-level item needs one.
export type TopMenuItem = MenuItem & { icon: LucideIcon }

export type MenuGroup = { heading?: string; items: TopMenuItem[] }

export function hasItems(item: MenuItem): item is MenuItem & { items: MenuItem[] } {
  return item.items !== undefined && item.items.length > 0
}

type Match = { trail: string[]; length: number }

function isAt({ to, end }: MenuItem, path: string) {
  return path === to || (end !== true && path.startsWith(`${to}/`))
}

function matches(items: MenuItem[], path: string, above: string[]): Match[] {
  return items.flatMap((item) => {
    const trail = [...above, item.id]
    const below = matches(item.items ?? [], path, trail)

    return isAt(item, path) ? [{ trail, length: item.to!.length }, ...below] : below
  })
}

// The ids from the top of the menu down to the item of the current page.
export function currentTrail(menu: MenuGroup[], pathname: string): string[] {
  const path = pathname.length > 1 ? pathname.replace(/\/$/, '') : pathname
  const found = matches(
    menu.flatMap((group) => group.items),
    path,
    [],
  )
  const best = found.sort((a, b) => b.length - a.length)[0]

  return best?.trail ?? []
}
