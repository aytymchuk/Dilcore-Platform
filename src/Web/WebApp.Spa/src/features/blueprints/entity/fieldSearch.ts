import { childrenOf, type DraftField } from './fieldDraft'
import type { FieldName } from './fieldNames'

// The keys of the fields whose name or schema name holds the term, and of those that hold them.
export function matching(
  fields: DraftField[],
  names: Map<string, FieldName>,
  term: string,
): Set<string> {
  const sought = term.trim().toLowerCase()
  const found = new Set<string>()
  function visit(field: DraftField): boolean {
    const texts = [field.name, names.get(field.key)?.shown ?? '']
    const isMatch = texts.some((text) => text.toLowerCase().includes(sought))
    const below = childrenOf(field).map(visit)
    const isShown = isMatch || below.includes(true)
    if (isShown) {
      found.add(field.key)
    }

    return isShown
  }

  fields.forEach(visit)
  // Each field before the fields it holds.
  const order = (list: DraftField[]): string[] =>
    list.flatMap((field) => [field.key, ...order(childrenOf(field))])

  return new Set(order(fields).filter((key) => found.has(key)))
}
