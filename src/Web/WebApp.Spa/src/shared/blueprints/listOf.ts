// Names as a sentence reads them, such as "A, B and C".
export function listOf(names: string[]) {
  const last = names.at(-1) ?? ''

  return names.length > 1 ? `${names.slice(0, -1).join(', ')} and ${last}` : last
}
