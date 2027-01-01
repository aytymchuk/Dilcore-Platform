import { useId } from 'react'
import { Link } from 'react-router'

import { FormHeader } from '@/shared/forms/FormHeader'
import type { Blocker, Blockers } from '@/shared/result/result'
import { Button } from '@/shared/ui/button'
import { DialogClose } from '@/shared/ui/dialog'

import type { Entity } from './entity'

type Props = { entity: Entity; listPath: string; blockers: Blockers }

function kindOf({ kind, relatedName }: Blocker, entity: Entity) {
  if (kind === 'records') {
    return 'It has records'
  }

  return kind === 'basedOn' ? `Based on ${entity.name}` : `Relationship with ${relatedName}`
}

// Where the person can remove what is in the way. Records have no page yet.
function addressOf({ id, kind, relatedId }: Blocker, listPath: string) {
  if (kind === 'records') {
    return null
  }

  return kind === 'basedOn'
    ? `${listPath}/${id}/settings`
    : `${listPath}/${relatedId}/relationships`
}

function OpenLink({ blocker, listPath }: { blocker: Blocker; listPath: string }) {
  const address = addressOf(blocker, listPath)
  if (address === null) {
    return null
  }

  return (
    <Button asChild variant="outline" size="sm" className="max-md:h-11">
      <Link to={address} aria-label={`Open ${blocker.name}`}>
        Open
      </Link>
    </Button>
  )
}

function howMany(total: number) {
  return total === 1
    ? '1 thing still uses it. Remove it first, then try again.'
    : `${total} things still use it. Remove them first, then try again.`
}

export function BlockedDeletion({ entity, listPath, blockers }: Props) {
  const { total, items } = blockers
  const titleId = useId()
  const introId = useId()

  return (
    <>
      <FormHeader
        title={`${entity.name} cannot be deleted yet`}
        intro={howMany(total)}
        titleId={titleId}
        introId={introId}
      />
      <ul className="min-h-0 overflow-y-auto px-4 md:px-6">
        {items.map((blocker) => (
          <li key={blocker.id} className="flex items-center gap-3 border-b py-3 last:border-b-0">
            <div className="min-w-0 flex-1">
              <p className="font-medium break-all">{blocker.name}</p>
              <p className="text-[13px] break-all text-muted-foreground">
                {kindOf(blocker, entity)}
              </p>
            </div>
            <OpenLink blocker={blocker} listPath={listPath} />
          </li>
        ))}
      </ul>
      {total > items.length && (
        <p className="px-4 pb-3 text-[13px] text-muted-foreground md:px-6">
          Showing {items.length} of {total}.
        </p>
      )}
      <div className="flex shrink-0 justify-end border-t px-4 py-3 md:px-6">
        <DialogClose asChild>
          <Button type="button" variant="outline">
            Close
          </Button>
        </DialogClose>
      </div>
    </>
  )
}
