import { createContext, type ReactNode, useContext } from 'react'

import type { Services } from './services'

const ServicesContext = createContext<Services | undefined>(undefined)

export function ServicesProvider({
  services,
  children,
}: {
  services: Services
  children: ReactNode
}) {
  return <ServicesContext value={services}>{children}</ServicesContext>
}

export function useServices() {
  const services = useContext(ServicesContext)

  if (!services) {
    throw new Error('ServicesProvider is missing.')
  }

  return services
}
