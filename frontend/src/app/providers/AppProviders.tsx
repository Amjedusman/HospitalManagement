
import type { ReactNode } from 'react'
import { BrowserRouter } from 'react-router-dom'

import { QueryProvider } from './QueryProvider'
import { AuthProvider } from '@/features/auth/context/AuthContext'

import AppRouter from '@/app/router/AppRouter'

interface AppProvidersProps {
  children?: ReactNode
}

export default function AppProviders({
  children,
}: AppProvidersProps) {
  return (
    <QueryProvider>
      <BrowserRouter>
        <AuthProvider>
          {children ?? <AppRouter />}
        </AuthProvider>
      </BrowserRouter>
    </QueryProvider>
  )
}
