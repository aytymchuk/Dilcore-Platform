import { XIcon } from 'lucide-react'
import { Dialog } from 'radix-ui'
import { useRef } from 'react'

import type { MenuGroup } from './menu'
import { MenuGroups } from './MenuGroups'
import type { TreeProps } from './MenuTree'

type Props = Omit<TreeProps, 'rowClassName' | 'onNavigate'> & {
  menu: MenuGroup[]
  // The item the sheet was opened at, which gets the focus.
  at?: string
  // Where the focus goes back to.
  opener: HTMLElement
  onClose: () => void
}

function SheetHeader() {
  return (
    <div className="flex items-center justify-between border-b py-1 pr-2 pl-4">
      <Dialog.Title className="font-semibold">Menu</Dialog.Title>
      <Dialog.Close
        aria-label="Close"
        className="flex size-11 items-center justify-center rounded-md outline-none focus-visible:ring-[3px] focus-visible:ring-ring"
      >
        <XIcon className="size-4" />
      </Dialog.Close>
    </div>
  )
}

// The whole menu, over the lower part of the page.
export function MenuSheet({ at, opener, onClose, ...tree }: Props) {
  const content = useRef<HTMLDivElement>(null)

  function focusItem(event: Event) {
    const item = content.current?.querySelector<HTMLElement>(`[data-menu-item="${at}"]`)
    if (item) {
      event.preventDefault()
      item.focus()
    }
  }

  // Radix returns the focus only to a `Dialog.Trigger`, and several buttons open this sheet.
  function focusOpener(event: Event) {
    event.preventDefault()
    opener.focus()
  }

  return (
    <Dialog.Root open onOpenChange={onClose}>
      <Dialog.Portal>
        <Dialog.Overlay className="fixed inset-0 z-50 bg-black/40" />
        <Dialog.Content
          ref={content}
          aria-describedby={undefined}
          onOpenAutoFocus={focusItem}
          onCloseAutoFocus={focusOpener}
          className="fixed inset-x-0 bottom-0 z-50 flex max-h-[85svh] flex-col rounded-t-[10px] border-t bg-card outline-none"
        >
          <SheetHeader />
          <div className="overflow-y-auto p-3">
            <MenuGroups {...tree} onNavigate={onClose} rowClassName="min-h-11" />
          </div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  )
}
