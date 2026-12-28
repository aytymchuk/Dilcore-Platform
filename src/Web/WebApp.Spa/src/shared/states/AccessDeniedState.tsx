import { accessDeniedTitle } from '@/shared/result/result'

// It has no button: trying again cannot help, and a browser refresh checks again.
export function AccessDeniedState() {
  return (
    <div role="alert" className="flex flex-col items-center gap-3 py-12 text-center">
      <h2 className="text-xl font-semibold">{accessDeniedTitle}</h2>
      <p className="text-muted-foreground">
        You do not have permission for this. Ask a workspace owner.
      </p>
    </div>
  )
}
