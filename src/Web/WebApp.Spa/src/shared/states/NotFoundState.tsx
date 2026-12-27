import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'

export function NotFoundState() {
  return (
    <div className="flex flex-col items-center gap-3 py-12 text-center">
      <h1 className="text-2xl font-semibold">Page not found</h1>
      <p className="text-muted-foreground">There is nothing at this address.</p>
      <Button asChild>
        <Link to="/">Go to home</Link>
      </Button>
    </div>
  )
}
