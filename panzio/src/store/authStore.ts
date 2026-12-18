import { create } from 'zustand'
import api, { clearCsrfToken, getApiStatus } from '../lib/api'
import type { User } from '../types'

interface AuthState {
  user: User | null
  initialized: boolean
  loading: boolean
  initialize: () => Promise<void>
  signIn: (email: string, password: string) => Promise<User>
  register: (details: {
    name: string
    email: string
    phoneNumber?: string
    password: string
  }) => Promise<User>
  signOut: () => Promise<void>
  updateProfile: (details: { name: string; email: string; phoneNumber?: string }) => Promise<User>
  changePassword: (currentPassword: string, newPassword: string) => Promise<void>
  clearUser: () => void
}

export const useAuthStore = create<AuthState>((set) => ({
  user: null,
  initialized: false,
  loading: false,
  initialize: async () => {
    set({ loading: true })
    try {
      const { data } = await api.get<User>('/auth/me')
      set({ user: data })
    } catch (error) {
      if (getApiStatus(error) === 401) set({ user: null })
    } finally {
      set({ initialized: true, loading: false })
    }
  },
  signIn: async (email, password) => {
    const { data } = await api.post<User>('/auth/login', { email, password })
    clearCsrfToken()
    set({ user: data })
    return data
  },
  register: async (details) => {
    const { data } = await api.post<User>('/auth/register', details)
    clearCsrfToken()
    set({ user: data })
    return data
  },
  signOut: async () => {
    await api.post('/auth/logout')
    set({ user: null })
    clearCsrfToken()
  },
  updateProfile: async (details) => {
    const { data } = await api.put<User>('/auth/profile', details)
    set({ user: data })
    return data
  },
  changePassword: async (currentPassword, newPassword) => {
    await api.put('/auth/change-password', { currentPassword, newPassword })
    set({ user: null })
    clearCsrfToken()
  },
  clearUser: () => {
    set({ user: null })
    clearCsrfToken()
  },
}))
