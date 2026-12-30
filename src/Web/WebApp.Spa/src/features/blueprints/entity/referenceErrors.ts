import { RequestError } from '@/shared/data/RequestError'
import type { FieldErrors } from '@/shared/forms/fieldErrors'
import type { AppError } from '@/shared/result/result'

import { isRefusedSide } from './relationships'
import { lowerFirst } from './useTyped'

// Where the API puts what it says about one of the relationships of a new entity.
const referenceKey = /^references\[(\d+)\](?:\.(\w+))?$/i

type Entry = [string, string[], AppError]

function entriesOf(error: Error | null): Entry[] {
  const errors = error instanceof RequestError ? error.errors : []

  return errors.flatMap((one) =>
    Object.entries(one.fieldErrors ?? {}).map(([key, messages]): Entry => [
      key,
      messages ?? [],
      one,
    ]),
  )
}

// What was said about the relationship at `index`: refusals that name one of its two names or
// schema names, and messages about its fields.
export function referenceErrors(error: Error | null, index: number) {
  const about = entriesOf(error).flatMap(([key, messages, one]) => {
    const match = referenceKey.exec(key)

    return match && Number(match[1]) === index ? [{ key, property: match[2], messages, one }] : []
  })
  const refusals = about.filter(({ property, one }) => !property && isRefusedSide(one))
  const fields = about.filter(({ property, one }) => property || isRefusedSide(one) === false)
  const byField: FieldErrors = Object.fromEntries(
    fields.map(({ key, property, messages }) => [property ? lowerFirst(property) : key, messages]),
  )

  return { refusals: refusals.map(({ one }) => one), byField }
}

// What was said about the request as a whole, or about the new entity itself.
export function entityErrors(error: Error | null): FieldErrors {
  const own = entriesOf(error).filter(([key]) => referenceKey.test(key) === false)

  return Object.fromEntries(own.map(([key, messages]) => [key, messages]))
}
