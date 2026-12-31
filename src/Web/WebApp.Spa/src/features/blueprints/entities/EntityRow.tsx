import { Link } from 'react-router'

import { listOf } from '@/shared/blueprints/listOf'

import type { Entity } from './getEntities'

const muted = 'text-[13px] leading-[18px] text-muted-foreground'

function fieldCount(count: number) {
  return count === 1 ? '1 field' : `${count} fields`
}

function details({ fieldCount: count, tags }: Entity) {
  const counted = fieldCount(count)

  return tags.length > 0 ? `${counted} · ${tags.join(', ')}` : counted
}

function connections({ connects, connectsTo }: Entity) {
  if (connects.length > 0) {
    return `Connects ${connects.join(' and ')}`
  }

  return connectsTo.length > 0 ? `Connects to ${connectsTo.join(', ')}` : undefined
}

export function EntityRow(entity: Entity) {
  const { id, name, schemaName, description, baseOnly, baseFor } = entity
  const connected = connections(entity)

  return (
    <li className="flex flex-wrap gap-x-6 gap-y-1 border-b py-3.5">
      <div className="flex min-w-0 flex-[3_1_300px] flex-col gap-0.5">
        <p className="flex flex-wrap items-center gap-2 break-words">
          <Link to={id} className="min-w-0 font-semibold break-all hover:underline">
            {name}
          </Link>
          <span className={`${muted} min-w-0 break-all`}>{schemaName}</span>
          {baseOnly && (
            <span className="rounded-sm border px-2 py-1 text-xs font-medium">Base only</span>
          )}
        </p>
        {description && <p className="break-words text-muted-foreground">{description}</p>}
      </div>
      <div className="flex min-w-0 flex-[2_1_240px] flex-col gap-0.5">
        {connected && <p className="break-all">{connected}</p>}
        {baseFor.length > 0 && <p className="break-all">Base for {listOf(baseFor)}</p>}
        <p className={`${muted} break-all`}>{details(entity)}</p>
      </div>
    </li>
  )
}
