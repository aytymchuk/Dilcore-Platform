import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'

// One message for unknown and forbidden, so that it does not tell which workspaces exist.
export function UnavailableState() {
  return (
    <div className="flex flex-col items-center gap-3 py-12 text-center">
      <h1 className="text-2xl font-semibold">Workspace not available</h1>
      <p className="text-muted-foreground">It does not exist, or you do not have access to it.</p>
      <Button asChild>
        <Link to="/">Back to workspaces</Link>
      </Button>
    </div>
  )
}
