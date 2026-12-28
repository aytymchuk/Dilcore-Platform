import { Button } from '@/shared/ui/button'

export function LoginFailedPage() {
  return (
    <div className="flex flex-col items-center gap-3 py-12 text-center">
      <h1 className="text-2xl font-semibold">Sign-in did not work</h1>
      <p className="text-muted-foreground">You were not signed in. You can try again.</p>
      <Button asChild>
        {/* A full page load: the BFF answers this address, not the router. */}
        <a href="/bff/login">Try again</a>
      </Button>
    </div>
  )
}
