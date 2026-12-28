import { TenantSwitcher } from '@/features/tenancy/list'
import { useCurrentTenant } from '@/features/tenancy/workspace'

// Joins the slices. The system name stands in until the display name is known.
export function WorkspaceSwitcher({ tenant }: { tenant: string }) {
  const { data } = useCurrentTenant(tenant)

  return <TenantSwitcher tenant={data?.systemName ?? tenant} label={data?.name ?? tenant} />
}
