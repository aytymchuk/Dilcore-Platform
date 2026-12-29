import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'

import { pageSearch } from './pageSearch'

type StepProps = { label: string; page: number; isAvailable: boolean }

// A link, because the page is part of the address. At either end there is nowhere to go.
function Step({ label, page, isAvailable }: StepProps) {
  if (isAvailable) {
    return (
      <Button asChild variant="outline" className="h-11 md:h-9">
        <Link to={pageSearch(page)}>{label}</Link>
      </Button>
    )
  }

  return (
    <Button variant="outline" className="h-11 md:h-9" disabled>
      {label}
    </Button>
  )
}

export function Pager({ page, lastPage }: { page: number; lastPage: number }) {
  return (
    <nav aria-label="Pages" className="flex items-center gap-3">
      <Step label="Previous" page={page - 1} isAvailable={page > 1} />
      <p className="text-[13px] leading-[18px] text-muted-foreground">
        Page {page} of {lastPage}
      </p>
      <Step label="Next" page={page + 1} isAvailable={page < lastPage} />
    </nav>
  )
}
