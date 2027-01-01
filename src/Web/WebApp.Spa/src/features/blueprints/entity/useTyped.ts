import { useState } from 'react'

import { RequestError } from '@/shared/data/RequestError'
import type { FieldErrors } from '@/shared/forms/fieldErrors'

import { refusalErrors, type SideKey } from './relationshipDraft'

export type TypedValues = Partial<Record<SideKey, string>>

export function lowerFirst(key: string) {
  return key.charAt(0).toLowerCase() + key.slice(1)
}

// The API names the fields of a request with a capital.
function requestErrors(error: Error | null) {
  const errors = error instanceof RequestError ? error.errors : []
  const byField = errors.flatMap(({ fieldErrors }) => Object.entries(fieldErrors ?? {}))

  return {
    errors,
    byField: Object.fromEntries(byField.map(([key, value]) => [lowerFirst(key), value])),
  }
}

// What was typed about a relationship, and which of the server's messages are out of date.
export function useTyped() {
  const [typed, setTyped] = useState<TypedValues>({})
  const [isSubmitted, setSubmitted] = useState(false)
  const [edited, setEdited] = useState<string[]>([])
  // The schema names whose input was asked for. Until changed, they stay the API's to make.
  const [opened, setOpened] = useState<SideKey[]>([])

  function change(values: TypedValues, keys: string[] = Object.keys(values)) {
    setTyped((current) => ({ ...current, ...values }))
    outdate(keys)
  }

  // Leaves out the server's messages for these inputs, whose values are no longer the refused ones.
  function outdate(keys: string[]) {
    setEdited((current) => [...current, ...keys])
  }

  function open(key: SideKey) {
    setOpened((current) => [...current, key])
  }

  function submit() {
    setSubmitted(true)
  }

  // What was refused before stays out of date until a request goes out again.
  function markSent() {
    setEdited([])
  }

  function reset() {
    setTyped({})
    setSubmitted(false)
    setEdited([])
    setOpened([])
  }

  // Leaves out the messages for what has been edited since.
  function current(errors: FieldErrors): FieldErrors {
    return Object.fromEntries(
      Object.entries(errors).filter(([key]) => edited.includes(key) === false),
    )
  }

  // The API's messages, until their field is edited.
  function apiErrors(error: Error | null): FieldErrors {
    const { errors, byField } = requestErrors(error)

    return current({ ...byField, ...refusalErrors(errors) })
  }

  return {
    typed,
    opened,
    isSubmitted,
    change,
    outdate,
    open,
    submit,
    markSent,
    reset,
    current,
    apiErrors,
  }
}

export type Typed = ReturnType<typeof useTyped>
