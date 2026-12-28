import { useRefreshProfile } from '@/features/identity/profile'
import { RegisterPage } from '@/features/identity/register'
import { useSession } from '@/features/identity/session'

// Joins the slices: the claims prefill the form, and registering refreshes the profile.
export function RegisterRoute() {
  const { data } = useSession()
  const refreshProfile = useRefreshProfile()

  return data ? <RegisterPage defaults={data} onSettled={() => void refreshProfile()} /> : null
}
