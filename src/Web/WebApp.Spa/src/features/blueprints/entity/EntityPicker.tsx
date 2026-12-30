import { cn } from 'cn'
import { ChevronDown } from 'lucide-react'
import { type KeyboardEvent, useId, useRef, useState } from 'react'

import { NoMatch } from '@/shared/states/NoMatch'
import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'
import { Popover, PopoverContent, PopoverTrigger } from '@/shared/ui/popover'

export type Choice = { id: string; name: string }

type Props = {
  label: string
  hint: string
  options: Choice[]
  value?: Choice
  onPick: (choice: Choice) => void
}

function Matches({ found, term, value, onPick, onClear }: ListProps) {
  if (found.length === 0) {
    return <NoMatch term={term} onClear={onClear} />
  }

  return (
    <ul className="max-h-48 overflow-y-auto">
      {found.map((choice) => (
        <li key={choice.id}>
          <Button
            type="button"
            variant="ghost"
            className={cn(
              'h-auto min-h-9 w-full justify-start py-2 text-left break-all whitespace-normal max-md:min-h-11',
              choice.id === value?.id && 'bg-accent',
            )}
            aria-current={choice.id === value?.id ? 'true' : undefined}
            onClick={() => onPick(choice)}
          >
            {choice.name}
          </Button>
        </li>
      ))}
    </ul>
  )
}

type ListProps = {
  found: Choice[]
  term: string
  value?: Choice
  onPick: (choice: Choice) => void
  onClear: () => void
}

function Search({ options, value, onPick }: Omit<Props, 'label' | 'hint'>) {
  const [term, setTerm] = useState('')
  const wanted = term.trim().toLowerCase()
  const found = options.filter(({ name }) => name.toLowerCase().includes(wanted))
  const input = useRef<HTMLInputElement>(null)

  // The button that cleared the search goes away, so the focus goes back to the search.
  function clear() {
    setTerm('')
    input.current?.focus()
  }

  // Enter takes the first match, and never sends the form behind.
  function pickFirst(event: KeyboardEvent) {
    if (event.key === 'Enter') {
      event.preventDefault()
      found.slice(0, 1).forEach(onPick)
    }
  }

  return (
    <div className="grid gap-2">
      <Input
        ref={input}
        aria-label="Search entities"
        placeholder="Search entities"
        autoComplete="off"
        className="max-md:h-11"
        value={term}
        onChange={(event) => setTerm(event.target.value)}
        onKeyDown={pickFirst}
      />
      <Matches found={found} term={term.trim()} value={value} onPick={onPick} onClear={clear} />
    </div>
  )
}

// A list of entities with a search.
export function EntityPicker({ label, hint, options, value, onPick }: Props) {
  const [isOpen, setOpen] = useState(false)
  const id = useId()

  function pick(choice: Choice) {
    onPick(choice)
    setOpen(false)
  }

  return (
    <div className="grid gap-2">
      <span id={`${id}-label`} className="text-sm font-medium break-words">
        {label}
      </span>
      <Popover modal open={isOpen} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button
            type="button"
            variant="outline"
            id={id}
            aria-labelledby={`${id}-label ${id}`}
            aria-describedby={`${id}-hint`}
            className="w-full justify-between font-normal max-md:h-11"
          >
            <span className="truncate">{value?.name ?? 'Choose an entity'}</span>
            <ChevronDown aria-hidden="true" />
          </Button>
        </PopoverTrigger>
        <PopoverContent className="w-(--radix-popover-trigger-width)">
          <Search options={options} value={value} onPick={pick} />
        </PopoverContent>
      </Popover>
      <p id={`${id}-hint`} className="text-[13px] break-words text-muted-foreground">
        {hint}
      </p>
    </div>
  )
}
