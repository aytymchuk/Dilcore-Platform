import type { Status } from './fieldChanges'
import type { RowErrors } from './fieldErrorPlaces'
import type { FieldName } from './fieldNames'

// What every row of the list of fields needs.
export type Tree = {
  names: Map<string, FieldName>
  status: Map<string, Status>
  errors: Map<string, RowErrors>
  isViewOnly: boolean
  // Rows that come from a base. Nothing on them can be pressed, apart from opening a group.
  isInherited?: boolean
  isWide: boolean
  isSearching: boolean
  isOpen: (key: string) => boolean
  // Left out of a search's result otherwise.
  isShown: (key: string) => boolean
  toggle: (key: string) => void
  move: (key: string, offset: number, button: HTMLElement) => void
  edit: (key: string) => void
  add: (parentKey: string) => void
}
