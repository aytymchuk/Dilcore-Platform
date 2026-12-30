import type { Entity } from './entity'

function Value({ label, value }: { label: string; value: string }) {
  return (
    <div className="grid gap-1">
      <dt className="text-sm font-medium">{label}</dt>
      <dd className="break-all">{value}</dd>
    </div>
  )
}

export function ReadOnlySettings({ entity }: { entity: Entity }) {
  const { name, schemaName, description, tags, baseOnly, basedOn } = entity

  return (
    <dl className="grid gap-4">
      <Value label="Name" value={name} />
      <Value label="Schema name" value={schemaName} />
      {basedOn?.name && <Value label="Based on" value={basedOn.name} />}
      <Value label="Description" value={description || 'None'} />
      <Value label="Tags" value={tags.join(', ') || 'None'} />
      <Value label="Used only as a base" value={baseOnly ? 'Yes' : 'No'} />
    </dl>
  )
}
