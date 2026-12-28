import { useProfile } from '@/features/identity/profile'
import { UserMenu } from '@/features/identity/user-menu'

export function CurrentUserMenu() {
  const { data } = useProfile()

  return data ? <UserMenu name={`${data.firstName} ${data.lastName}`} email={data.email} /> : null
}
