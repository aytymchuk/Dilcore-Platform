import { Button } from '@/shared/ui/button'

type Props = { title?: string; message: string; onRetry: () => void }

export function ErrorState({ title = 'Something did not work', message, onRetry }: Props) {
  return (
    <div role="alert" className="flex flex-col items-center gap-3 py-12 text-center">
      <h2 className="text-xl font-semibold">{title}</h2>
      <p className="text-muted-foreground">{message}</p>
      <Button type="button" onClick={onRetry}>
        Try again
      </Button>
    </div>
  )
}
