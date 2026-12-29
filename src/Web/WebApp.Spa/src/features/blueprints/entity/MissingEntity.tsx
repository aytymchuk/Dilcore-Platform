import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'

export function MissingEntity({ listPath }: { listPath: string }) {
  return (
    <div className="flex flex-col items-center gap-3 py-12 text-center">
      <h1 className="text-2xl font-semibold">Not found</h1>
      <p className="text-muted-foreground">There is no entity at this address.</p>
      <Button asChild>
        <Link to={listPath}>Back to entities</Link>
      </Button>
    </div>
  )
}
