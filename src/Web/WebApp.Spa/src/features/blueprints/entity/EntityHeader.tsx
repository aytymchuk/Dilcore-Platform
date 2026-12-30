import { cn } from 'cn'
import { Link, NavLink } from 'react-router'

import { BaseLines } from './BaseLines'
import type { Entity } from './entity'
import { sections } from './sections'

type Props = { entity: Entity; listPath: string; isViewOnly: boolean }

function tabStyle({ isActive }: { isActive: boolean }) {
  return cn(
    'flex h-11 items-center border-b-2 px-3 text-sm font-medium outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50 md:h-9',
    isActive ? 'border-primary' : 'border-transparent text-muted-foreground hover:text-foreground',
  )
}

export function EntityHeader({ entity, listPath, isViewOnly }: Props) {
  const { id, name, schemaName, description, connects } = entity

  return (
    <div className="grid gap-4">
      <div className="grid gap-1">
        <Link to={listPath} className="justify-self-start text-[13px] text-muted-foreground">
          Entities
        </Link>
        <h1 className="text-2xl font-semibold break-all">{name}</h1>
        <p className="text-[13px] break-all text-muted-foreground">{schemaName}</p>
        {description && <p className="break-words">{description}</p>}
        <BaseLines entity={entity} listPath={listPath} />
        {connects.length > 0 && <p className="break-words">Connects {connects.join(' and ')}</p>}
      </div>
      {isViewOnly && (
        <p className="rounded-md border bg-card p-3">
          You can look around here. Ask the workspace owner if you need to change something.
        </p>
      )}
      {entity.basesIncomplete && (
        <p className="rounded-md border bg-card p-3">
          Some fields and relationships from a base are missing.
        </p>
      )}
      <nav aria-label="Parts of this entity" className="flex flex-wrap border-b">
        {sections.map((section) => (
          <NavLink key={section.path} to={`${listPath}/${id}/${section.path}`} className={tabStyle}>
            {section.label}
          </NavLink>
        ))}
      </nav>
    </div>
  )
}
