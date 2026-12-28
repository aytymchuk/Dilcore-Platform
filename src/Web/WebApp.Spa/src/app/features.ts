import { registerProfile } from '@/features/identity/profile'
import { registerRegistration } from '@/features/identity/register'
import { registerSession } from '@/features/identity/session'
import type { RegisterFeature } from '@/shared/di/services'

// Add each slice's registration function here.
export const featureRegistrations: RegisterFeature[] = [
  registerSession,
  registerProfile,
  registerRegistration,
]
