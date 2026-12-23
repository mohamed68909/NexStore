import {
  createContext,
  useContext,
  useState,
  useEffect,
  useCallback,
  type ReactNode,
} from 'react'
import type { UserDto } from '../types'
import { authService } from '../services/authService'

interface AuthContextValue {
  user: UserDto | null
  isLoading: boolean
  login: (user: UserDto) => void
  logout: () => void
  refreshUser: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserDto | null>(() => {
    try {
      const raw = localStorage.getItem('nexstore_user')
      return raw ? (JSON.parse(raw) as UserDto) : null
    } catch {
      return null
    }
  })
  const [isLoading, setIsLoading] = useState(false)

  const login = useCallback((userDto: UserDto) => {
    localStorage.setItem('nexstore_token', userDto.token)
    localStorage.setItem('nexstore_user', JSON.stringify(userDto))
    setUser(userDto)
  }, [])

  const logout = useCallback(() => {
    localStorage.removeItem('nexstore_token')
    localStorage.removeItem('nexstore_user')
    setUser(null)
  }, [])

  const refreshUser = useCallback(async () => {
    try {
      setIsLoading(true)
      const freshUser = await authService.me()
      localStorage.setItem('nexstore_user', JSON.stringify(freshUser))
      setUser(freshUser)
    } catch {
      logout()
    } finally {
      setIsLoading(false)
    }
  }, [logout])

  // Listen for global auth:logout event dispatched by axios interceptor
  useEffect(() => {
    const handler = () => logout()
    window.addEventListener('auth:logout', handler)
    return () => window.removeEventListener('auth:logout', handler)
  }, [logout])

  return (
    <AuthContext.Provider value={{ user, isLoading, login, logout, refreshUser }}>
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}
