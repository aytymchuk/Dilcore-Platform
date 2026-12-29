import { registerCreateEntity } from '@/features/blueprints/create'
import { registerEntities } from '@/features/blueprints/entities'
import { registerEntity } from '@/features/blueprints/entity'
import { registerPermissions } from '@/features/identity/permissions'
import { registerProfile } from '@/features/identity/profile'
import { registerRegistration } from '@/features/identity/register'
import { registerSession } from '@/features/identity/session'
import { registerCreateTenant } from '@/features/tenancy/create'
import { registerTenantList } from '@/features/tenancy/list'
import { registerWorkspaceSettings } from '@/features/tenancy/settings'
import { registerCurrentTenant } from '@/features/tenancy/workspace'
import type { RegisterFeature } from '@/shared/di/services'

// Add each slice's registration function here.
export const featureRegistrations: RegisterFeature[] = [
  registerSession,
  registerProfile,
  registerPermissions,
  registerRegistration,
  registerTenantList,
  registerCreateTenant,
  registerCurrentTenant,
  registerWorkspaceSettings,
  registerEntities,
  registerCreateEntity,
  registerEntity,
]
