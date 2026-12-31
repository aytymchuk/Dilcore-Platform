import { cn } from 'cn'
import { Plus, Search } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'

import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'

type Props = {
  entityName: string
  count: number
  // With many fields there is a search, and the head stays in view.
  isLong: boolean
  term: string
  onSearch: (term: string) => void
  onAdd?: () => void
}

// Whether the head has reached the top, where it shrinks.
function useStuck(isSticky: boolean) {
  const mark = useRef<HTMLDivElement>(null)
  const [isStuck, setStuck] = useState(false)

  useEffect(() => {
    // Only the newest entry says where the mark is now. A busy browser hands over several at once.
    function follow(entries: IntersectionObserverEntry[]) {
      setStuck(entries.at(-1)?.isIntersecting === false)
    }

    const observer = new IntersectionObserver(follow)
    if (isSticky) {
      observer.observe(mark.current!)
    }

    return () => observer.disconnect()
  }, [isSticky])

  return { mark, isStuck: isSticky && isStuck }
}

function Title({ entityName, count, isLong, isStuck }: Props & { isStuck: boolean }) {
  return (
    <div className={cn('flex min-w-0 flex-1 items-baseline gap-2', isStuck && 'max-md:sr-only')}>
      {isStuck && <span className="truncate font-semibold max-md:hidden">{entityName} /</span>}
      <h2 className="text-lg font-semibold">Fields</h2>
      {isLong && <span className="text-[13px] text-muted-foreground">{count} fields</span>}
    </div>
  )
}

function FindField({ term, onSearch }: Props) {
  return (
    <div className="relative min-w-0 flex-1 md:max-w-80">
      <Search
        aria-hidden="true"
        className="absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground"
      />
      <Input
        aria-label="Find a field"
        placeholder="Find a field"
        autoComplete="off"
        className="pl-9 max-md:h-11"
        value={term}
        onChange={(event) => onSearch(event.target.value)}
        // Not the form's Enter, which would save.
        onKeyDown={(event) => event.key === 'Enter' && event.preventDefault()}
      />
    </div>
  )
}

export function FieldsHead(props: Props) {
  const { isLong, onAdd } = props
  const { mark, isStuck } = useStuck(isLong)

  return (
    <>
      <div ref={mark} className="-mb-4 h-px" />
      <div
        data-stuck={isStuck || undefined}
        className={cn(
          'flex flex-wrap items-center gap-2 bg-background',
          isLong && 'sticky top-0 z-10 py-3',
          isStuck && 'border-b max-md:flex-nowrap',
        )}
      >
        <Title {...props} isStuck={isStuck} />
        {isLong && !isStuck && <div className="basis-full md:hidden" />}
        {isLong && <FindField {...props} />}
        {onAdd && (
          <Button
            type="button"
            variant="outline"
            className="max-md:h-11"
            data-add-field
            onClick={onAdd}
          >
            <Plus aria-hidden="true" />
            <span>
              Add<span className={cn(isStuck && 'max-md:sr-only')}> field</span>
            </span>
          </Button>
        )}
      </div>
    </>
  )
}
