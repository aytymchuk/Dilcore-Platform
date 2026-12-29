import { QueryClientProvider } from '@tanstack/react-query'
import type { ComponentProps } from 'react'
import { RouterProvider } from 'react-router/dom'

import type { Services } from '@/shared/di/services'
import { ServicesProvider } from '@/shared/di/ServicesProvider'
import { LoaderProvider } from '@/shared/loading/LoaderProvider'
import { ThemeProvider } from '@/shared/theme/ThemeProvider'
import { Toaster } from '@/shared/ui/sonner'

export function App({
  services,
  router,
}: {
  services: Services
  router: ComponentProps<typeof RouterProvider>['router']
}) {
  return (
    <ServicesProvider services={services}>
      <QueryClientProvider client={services.queryClient}>
        <ThemeProvider>
          <LoaderProvider>
            <RouterProvider router={router} />
          </LoaderProvider>
          <Toaster richColors closeButton />
        </ThemeProvider>
      </QueryClientProvider>
    </ServicesProvider>
  )
}
