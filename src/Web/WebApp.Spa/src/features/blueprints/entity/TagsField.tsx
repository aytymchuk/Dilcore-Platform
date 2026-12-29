import { Plus, X } from 'lucide-react'
import { type KeyboardEvent, useState } from 'react'

import { Field } from '@/shared/forms/Field'
import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'

import { changeOf } from './draft'
import type { SettingsFormState } from './useSettingsForm'

type Props = { form: SettingsFormState }

function TagChips({ form }: Props) {
  const { tags } = form.values

  return (
    <ul className="flex flex-wrap gap-2 empty:hidden" aria-label="Tags">
      {tags.map((tag) => (
        <li key={tag} className="flex min-w-0 items-center gap-1 rounded-sm border py-1 pl-2">
          <span className="text-sm break-all">{tag}</span>
          <Button
            type="button"
            variant="ghost"
            size="icon-xs"
            aria-label={`Remove tag ${tag}`}
            onClick={() => form.change({ tags: tags.filter((other) => other !== tag) })}
          >
            <X />
          </Button>
        </li>
      ))}
    </ul>
  )
}

function NewTag({ form }: Props) {
  // Enter adds the tag and does not save the form.
  function addOnEnter(event: KeyboardEvent) {
    if (event.key === 'Enter') {
      event.preventDefault()
      form.change({ tags: changeOf(form.values).tags, newTag: '' })
    }
  }

  return (
    <Field id="newTag" label="New tag" hint="Press Enter to add it." errors={form.errors.tags}>
      {(control) => (
        <Input
          {...control}
          autoFocus
          autoComplete="off"
          className="max-md:h-11"
          value={form.values.newTag}
          onChange={(event) => form.change({ newTag: event.target.value })}
          onKeyDown={addOnEnter}
        />
      )}
    </Field>
  )
}

export function TagsField({ form }: Props) {
  const [isAdding, setAdding] = useState(false)

  return (
    <div className="grid gap-2">
      <span className="text-sm font-medium">Tags</span>
      <TagChips form={form} />
      {isAdding ? (
        <NewTag form={form} />
      ) : (
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="justify-self-start max-md:h-11"
          onClick={() => setAdding(true)}
        >
          <Plus />
          Add tag
        </Button>
      )}
    </div>
  )
}
