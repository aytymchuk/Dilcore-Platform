// Marks a row that comes from a base entity.
export function FromTag({ base }: { base: string }) {
  return <span className="rounded-sm border px-2 py-1 text-xs font-medium">From {base}</span>
}
