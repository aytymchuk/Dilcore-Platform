import { Plus } from 'lucide-react'
import { type FormEvent, useLayoutEffect, useRef } from 'react'

import { useServices } from '@/shared/di/ServicesProvider'
import { UnplacedErrors } from '@/shared/forms/UnplacedErrors'
import { useKeptFocus } from '@/shared/forms/useKeptFocus'
import { useIsWide } from '@/shared/navigation/useIsWide'
import { FirstStep } from '@/shared/states/FirstStep'
import { Button } from '@/shared/ui/button'

import { ChangedOn } from './ChangedOn'
import type { Entity } from './entity'
import { moveField } from './fieldDraft'
import { FieldList } from './FieldList'
import { FieldPopups, type Popup } from './FieldPopups'
import { FieldsHead } from './FieldsHead'
import { matching } from './fieldSearch'
import { inheritedFields, inheritedNames } from './inherited'
import { OutdatedNotice } from './OutdatedNotice'
import { SaveBar } from './SaveBar'
import type { Tree } from './tree'
import type { FieldsDraft } from './useFieldsDraft'
import { usePopup } from './usePopup'

type Props = {
  entity: Entity
  listPath: string
  fields: FieldsDraft
  isViewOnly: boolean
  // Asks the server for the entity again.
  reload: () => Promise<{ data?: Entity; error: Error | null }>
  isReloading: boolean
}

// More top-level fields than this can be searched.
const longList = 10

// Moving a row takes the focus from its button, which gets it back.
function useMove(draft: FieldsDraft) {
  const button = useRef<HTMLElement>(null)

  useLayoutEffect(() => {
    button.current?.focus()
    button.current = null
  })

  return (key: string, offset: number, pressed: HTMLElement) => {
    button.current = pressed
    draft.change(moveField(draft.fields, key, offset))
  }
}

function useTree({ entity, fields: draft, isViewOnly }: Props, open: (popup: Popup) => void) {
  const isWide = useIsWide()
  const move = useMove(draft)
  const inherited = inheritedFields(entity.bases)
  const all = [...draft.fields, ...inherited.map(({ field }) => field)]
  const names = new Map([...draft.names, ...inheritedNames(all.slice(draft.fields.length))])
  const isLong = all.length > longList
  const isSearching = isLong && draft.term.trim() !== ''
  const found = isSearching ? matching(all, names, draft.term) : undefined
  const tree: Tree = {
    names,
    status: draft.status,
    errors: draft.errors,
    isViewOnly,
    isWide,
    isSearching,
    isOpen: (key) => isSearching || draft.open.has(key),
    isShown: (key) => found?.has(key) !== false,
    toggle: draft.toggle,
    move,
    edit: (key) => open({ kind: 'edit', key }),
    add: (parentKey) => open({ kind: 'add', parentKey }),
  }

  return { tree, isLong, inherited, count: all.length }
}

function NoFields({ entity, onAdd }: { entity: Entity; onAdd?: () => void }) {
  const thing = entity.name.toLowerCase()

  return (
    <FirstStep
      isSection
      title={onAdd ? 'Add the first field' : 'No fields yet'}
      description={`Fields hold what you want to know about each ${thing}, such as its number, date and total.`}
      action={
        onAdd && (
          <Button type="button" className="max-md:h-11" data-add-field onClick={onAdd}>
            <Plus aria-hidden="true" />
            Add field
          </Button>
        )
      }
    />
  )
}

// What did not happen, above the list.
function Notices({ fields: draft, reload, isReloading }: Props) {
  const { notifier } = useServices()
  const listErrors = draft.errors.get('')?.other
  const them = draft.dropped.length === 1 ? 'it' : 'them'

  async function loadLatest() {
    const { data, error } = await reload()
    if (error) {
      notifier.error('The latest version was not loaded', error.message)
      return
    }

    if (data) {
      draft.moveTo(data)
    }
  }

  return (
    <>
      {draft.isOutdated && (
        <OutdatedNotice isLoading={isReloading} onLoad={() => void loadLatest()} />
      )}
      {draft.dropped.length > 0 && (
        <p role="status" className="rounded-md border bg-primary/10 p-3">
          Someone else removed {draft.dropped.join(', ')}, so your changes to {them} were left out.
        </p>
      )}
      <UnplacedErrors
        errors={{ ...draft.generalErrors, ...(listErrors && { fields: listErrors }) }}
        placed={[]}
      />
    </>
  )
}

function Content(props: Props & { open: (popup: Popup) => void }) {
  const { entity, listPath, fields: draft, isViewOnly, open } = props
  const { tree, isLong, inherited, count } = useTree(props, open)
  const onAdd = isViewOnly ? undefined : () => open({ kind: 'add', parentKey: null })
  if (count === 0) {
    return <NoFields entity={entity} onAdd={onAdd} />
  }

  return (
    <>
      <FieldsHead
        entityName={entity.name}
        count={count}
        isLong={isLong}
        term={draft.term}
        onSearch={draft.setTerm}
        onAdd={onAdd}
      />
      <FieldList
        tree={tree}
        fields={draft.fields}
        inherited={inherited}
        term={draft.term}
        onClear={() => draft.setTerm('')}
      />
      <ChangedOn bases={entity.bases} listPath={listPath} section="fields" />
    </>
  )
}

// The fields of an entity. They are changed in the list, and saved together.
export function FieldsSection(props: Props) {
  const { entity, fields: draft, isViewOnly } = props
  const { formRef, remember } = useKeptFocus(draft.isSending)
  const { popup, open, close, giveBack } = usePopup<Popup>(formRef, '[data-add-field]')

  function submit(event: FormEvent) {
    event.preventDefault()
    if (isViewOnly) {
      return
    }

    draft.save()
  }

  return (
    <>
      <form
        noValidate
        aria-label="Fields"
        className="flex flex-1 flex-col gap-4"
        ref={formRef}
        onFocus={remember}
        onSubmit={submit}
      >
        <Notices {...props} />
        <fieldset disabled={draft.isSending} className="contents">
          <Content {...props} open={open} />
        </fieldset>
        {(draft.isDirty || draft.isSending) && (
          <SaveBar
            draft={draft}
            isViewOnly={isViewOnly}
            onDiscard={() => open({ kind: 'discard' })}
          />
        )}
      </form>
      {popup && (
        <FieldPopups
          popup={popup}
          entity={entity}
          draft={draft}
          isViewOnly={isViewOnly}
          onClose={close}
          onCloseAutoFocus={giveBack}
        />
      )}
    </>
  )
}
