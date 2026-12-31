import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'

import { type Address, addressOf } from './pageSearch'

type StepProps = { label: string; to: string; isAvailable: boolean }

// A link, because the page is part of the address. At either end there is nowhere to go.
function Step({ label, to, isAvailable }: StepProps) {
  if (isAvailable) {
    return (
      <Button asChild variant="outline" className="h-11 md:h-9">
        <Link to={to}>{label}</Link>
      </Button>
    )
  }

  return (
    <Button variant="outline" className="h-11 md:h-9" disabled>
      {label}
    </Button>
  )
}

export function Pager({ address, lastPage }: { address: Address; lastPage: number }) {
  const { page } = address
  const at = (other: number) => addressOf({ ...address, page: other })

  return (
    <nav aria-label="Pages" className="flex items-center gap-3">
      <Step label="Previous" to={at(page - 1)} isAvailable={page > 1} />
      <p className="text-[13px] leading-[18px] text-muted-foreground">
        Page {page} of {lastPage}
      </p>
      <Step label="Next" to={at(page + 1)} isAvailable={page < lastPage} />
    </nav>
  )
}
