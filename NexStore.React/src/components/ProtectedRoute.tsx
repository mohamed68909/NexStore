import { Navigate } from 'react-router-dom'
import { type ReactNode } from 'react'
import { useAuth } from '../context/AuthContext'

interface Props {
  children: ReactNode
  redirectTo?: string
}

export function ProtectedRoute({ children, redirectTo = '/login' }: Props) {
  const { user } = useAuth()
  if (!user) return <Navigate to={redirectTo} replace />
  return <>{children}</>
}
