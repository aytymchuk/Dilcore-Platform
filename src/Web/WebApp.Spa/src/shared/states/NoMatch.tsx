import { Button } from '@/shared/ui/button'

import { NoMatchesPicture } from './pictures'

type Props = {
  term?: string
  // Filters are on too, or instead of a term.
  hasFilters?: boolean
  onClear: () => void
}

// A search or filter without a result. It never offers to create the first item.
export function NoMatch({ term, hasFilters = false, onClear }: Props) {
  return (
    <div role="status" className="flex flex-col items-center gap-3 py-10 text-center">
      <NoMatchesPicture />
      <h2 className="text-lg font-semibold break-all">
        {term ? `Nothing matches “${term}”` : 'Nothing matches these filters'}
      </h2>
      <p className="text-muted-foreground">
        {hasFilters
          ? 'Remove a filter or search for another word.'
          : 'Check the spelling, or search for another word.'}
      </p>
      <Button variant="outline" onClick={onClear}>
        {hasFilters ? 'Clear all' : 'Clear search'}
      </Button>
    </div>
  )
}
