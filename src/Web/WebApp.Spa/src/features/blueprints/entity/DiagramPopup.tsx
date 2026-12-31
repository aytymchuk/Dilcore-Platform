import { Maximize2 } from 'lucide-react'
import { useState } from 'react'

import { useRequestQuery } from '@/shared/data/useRequest'
import { QueryState } from '@/shared/states/QueryState'
import { Button } from '@/shared/ui/button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogTitle,
  DialogTrigger,
} from '@/shared/ui/dialog'

import { BasesNote } from './BasesNote'
import { DerivedNote } from './DerivedNote'
import { diagramOf, type Named, sentencesOf } from './diagram'
import { DiagramCanvas, type Press } from './DiagramCanvas'
import { layoutOf } from './diagramLayout'
import { type Entity, getEntity } from './entity'

type Show = (entity: Named) => void

function Shown({ entity, show }: { entity: Entity; show: Show }) {
  const press: Press = ({ id, name }, props) => (
    <button type="button" {...props} onClick={() => show({ id, name })} />
  )

  return (
    <div className="m-auto grid gap-4">
      {entity.basesIncomplete && <BasesNote />}
      {entity.derivedIncomplete && <DerivedNote />}
      <DiagramCanvas layout={layoutOf(diagramOf(entity), 'full')} press={press} />
      {/* The list of sentences is behind the popup. */}
      <ul className="sr-only">
        {sentencesOf(entity).map((sentence, index) => (
          <li key={index}>{sentence}</li>
        ))}
      </ul>
    </div>
  )
}

// Starts with the entity of the page, and follows the boxes that are pressed.
function Looking({ workspace, first }: { workspace: string; first: Named }) {
  const [shown, show] = useState(first)
  const query = useRequestQuery(getEntity, { workspace, id: shown.id })

  return (
    <>
      <div className="grid gap-1 border-b bg-background py-3 pr-16 pl-6">
        <DialogTitle className="leading-tight wrap-anywhere">
          What {shown.name} is connected to
        </DialogTitle>
        <DialogDescription>Press a box to look at it.</DialogDescription>
      </div>
      <div data-scroller className="flex flex-1 overflow-auto p-6">
        <QueryState query={query} errorTitle="The entity could not be loaded">
          {(entity) => <Shown key={entity.id} entity={entity} show={show} />}
        </QueryState>
      </div>
    </>
  )
}

export function DiagramPopup({ workspace, entity }: { workspace: string; entity: Named }) {
  return (
    <Dialog>
      <DialogTrigger asChild>
        <Button type="button" variant="outline" className="bg-background text-[13px]">
          <Maximize2 aria-hidden="true" />
          Full screen
        </Button>
      </DialogTrigger>
      <DialogContent className="bg-card md:top-4 md:right-4 md:bottom-4 md:left-4 md:max-h-none md:w-auto md:max-w-none md:translate-x-0 md:translate-y-0">
        <Looking workspace={workspace} first={{ id: entity.id, name: entity.name }} />
      </DialogContent>
    </Dialog>
  )
}
