import { Button } from '@/shared/ui/button'

import { NoMatchesPicture } from './pictures'

type Props = { term: string; onClear: () => void }

// A search or filter without a result. It never offers to create the first item.
export function NoMatch({ term, onClear }: Props) {
  return (
    <div role="status" className="flex flex-col items-center gap-3 py-10 text-center">
      <NoMatchesPicture />
      <h2 className="text-lg font-semibold break-all">Nothing matches “{term}”</h2>
      <p className="text-muted-foreground">Check the spelling, or search for another word.</p>
      <Button variant="outline" onClick={onClear}>
        Clear search
      </Button>
    </div>
  )
}
