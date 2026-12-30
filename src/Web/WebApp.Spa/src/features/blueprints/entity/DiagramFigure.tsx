import { Link } from 'react-router'

import { useIsWide } from '@/shared/navigation/useIsWide'

import { diagramOf, hasDiagram } from './diagram'
import { DiagramCanvas, type Press } from './DiagramCanvas'
import { layoutOf } from './diagramLayout'
import { DiagramPopup } from './DiagramPopup'
import type { Entity } from './entity'

type Props = { workspace: string; entity: Entity; listPath: string }

// Screen readers have the sentences, so the small diagram is out of their reach and the keyboard's.
function Drawing({ entity, listPath }: Omit<Props, 'workspace'>) {
  const layout = layoutOf(diagramOf(entity), 'small')
  const press: Press = ({ id }, props) => (
    <Link to={`${listPath}/${id}/relationships`} tabIndex={-1} {...props} />
  )

  return (
    <div aria-hidden="true" tabIndex={-1} className="overflow-x-auto">
      <DiagramCanvas layout={layout} press={press} />
    </div>
  )
}

// The entity and what is directly around it. On a phone there are only the sentences.
export function DiagramFigure({ workspace, entity, listPath }: Props) {
  const isShown = useIsWide() && hasDiagram(diagramOf(entity))
  if (isShown) {
    return (
      <figure className="w-full max-w-[640px] rounded-md border bg-card">
        <figcaption className="flex items-start gap-2 pt-3 pr-3 pl-4">
          <span aria-hidden="true" className="flex-1 text-[13px] text-muted-foreground">
            What {entity.name} is connected to. Press a box to look at it.
          </span>
          <DiagramPopup workspace={workspace} entity={entity} />
        </figcaption>
        <Drawing entity={entity} listPath={listPath} />
      </figure>
    )
  }

  return null
}
