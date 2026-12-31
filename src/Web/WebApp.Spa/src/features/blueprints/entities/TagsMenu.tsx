import { ChevronDown } from 'lucide-react'

import { Button } from '@/shared/ui/button'
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuTrigger,
} from '@/shared/ui/dropdown-menu'

type Props = {
  // Every tag of the workspace.
  tags: string[]
  chosen: string[]
  onChange: (chosen: string[]) => void
}

// The API takes no account of case in a tag, so neither does the menu.
function isSame(tag: string) {
  return (other: string) => other.toLowerCase() === tag.toLowerCase()
}

export function TagsMenu({ tags, chosen, onChange }: Props) {
  // A tag from the address that no entity has any more stays, so that it can be cleared.
  const gone = chosen.filter((tag) => tags.some(isSame(tag)) === false)
  const choices = [...tags, ...gone]

  function toggle(tag: string, isChosen: boolean) {
    const others = chosen.filter((other) => isSame(tag)(other) === false)
    onChange(isChosen ? [...others, tag] : others)
  }

  if (choices.length === 0) {
    return null
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button type="button" variant="outline" className="max-md:h-11">
          {chosen.length > 0 ? `Tags (${chosen.length})` : 'Tags'}
          <ChevronDown aria-hidden="true" />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="max-w-72">
        {choices.map((tag) => (
          <DropdownMenuCheckboxItem
            key={tag}
            className="break-all"
            checked={chosen.some(isSame(tag))}
            onCheckedChange={(isChosen) => toggle(tag, isChosen === true)}
            // The menu stays open for the next tag.
            onSelect={(event) => event.preventDefault()}
          >
            {tag}
          </DropdownMenuCheckboxItem>
        ))}
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
