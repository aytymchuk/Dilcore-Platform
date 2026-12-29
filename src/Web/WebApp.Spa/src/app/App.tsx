import { QueryClientProvider } from '@tanstack/react-query'
import type { ComponentProps } from 'react'
import { RouterProvider } from 'react-router/dom'

import type { Services } from '@/shared/di/services'
import { ServicesProvider } from '@/shared/di/ServicesProvider'
import { LoaderProvider } from '@/shared/loading/LoaderProvider'
import { ThemeProvider } from '@/shared/theme/ThemeProvider'
import { Toaster } from '@/shared/ui/sonner'

import type { AdminSection } from './adminSection'
import { adminSections as registeredSections } from './adminSections'
import { AdminSectionsContext } from './adminSectionsContext'

export function App({
  services,
  router,
  adminSections = registeredSections,
}: {
  services: Services
  router: ComponentProps<typeof RouterProvider>['router']
  // Replaced by tests.
  adminSections?: AdminSection[]
}) {
  return (
    <ServicesProvider services={services}>
      <QueryClientProvider client={services.queryClient}>
        <ThemeProvider>
          <AdminSectionsContext value={adminSections}>
            <LoaderProvider>
              <RouterProvider router={router} />
            </LoaderProvider>
          </AdminSectionsContext>
          <Toaster richColors closeButton />
        </ThemeProvider>
      </QueryClientProvider>
    </ServicesProvider>
  )
}
