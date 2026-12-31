import { Search } from 'lucide-react'
import type { RefObject } from 'react'

import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'

import type { Filters } from './pageSearch'
import { TagsMenu } from './TagsMenu'
import { useSearchText } from './useSearchText'

type Props = {
  filters: Filters
  tags: string[]
  searchBox: RefObject<HTMLInputElement | null>
  // `replace` keeps one history entry for a whole word, not one for each pause in it.
  onChange: (change: Partial<Filters>, options?: { replace: boolean }) => void
}

function SearchBox({ filters, searchBox, onChange }: Omit<Props, 'tags'>) {
  const { text, setText } = useSearchText(filters.search, (search) =>
    onChange({ search }, { replace: true }),
  )

  return (
    <div className="relative min-w-0 flex-[1_1_260px]">
      <Search
        aria-hidden="true"
        className="absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground"
      />
      <Input
        ref={searchBox}
        type="search"
        aria-label="Search entities"
        placeholder="Search by name, description or schema name"
        autoComplete="off"
        className="pl-9 max-md:h-11"
        value={text}
        onChange={(event) => setText(event.target.value)}
      />
    </div>
  )
}

export function EntityFilters(props: Props) {
  const { filters, tags, onChange } = props

  return (
    <div className="flex flex-wrap items-center gap-2">
      <SearchBox {...props} />
      <TagsMenu tags={tags} chosen={filters.tags} onChange={(next) => onChange({ tags: next })} />
      <Button
        type="button"
        variant="outline"
        aria-pressed={filters.baseOnly}
        className="aria-pressed:border-primary aria-pressed:bg-accent aria-pressed:text-primary-text max-md:h-11 dark:aria-pressed:border-primary dark:aria-pressed:bg-accent"
        onClick={() => onChange({ baseOnly: filters.baseOnly === false })}
      >
        Base only
      </Button>
    </div>
  )
}
