import { useArea } from './useArea'

export function AdminMark() {
  const { isAdmin } = useArea()

  return isAdmin ? (
    <span className="shrink-0 rounded-[2px] border bg-background px-2 py-0.5 text-xs font-medium tracking-[0.025em]">
      Admin
    </span>
  ) : null
}
