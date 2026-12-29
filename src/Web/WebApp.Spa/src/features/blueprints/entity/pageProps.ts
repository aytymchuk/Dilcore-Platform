export type PageProps = {
  tenant: string
  // The address of the list of entities.
  listPath: string
  // The person may look at the entity and change nothing.
  isViewOnly: boolean
  onChanged: () => void
  onDeleted: () => void
}
