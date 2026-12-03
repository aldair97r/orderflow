import { api } from '../api/client'
import { useAuthStore } from './session'

export async function login(email: string, password: string) {
  // retryOn401 = false: un 401 en el login significa "credenciales malas", no "refresca".
  const { accessToken } = await api<{ accessToken: string }>(
    '/api/v1/auth/login',
    { method: 'POST', body: JSON.stringify({ email, password }) },
    false,
  )
  useAuthStore.getState().signIn(accessToken)
}

export async function logout() {
  try {
    await api('/api/v1/auth/logout', { method: 'POST' }, false)
  } finally {
    useAuthStore.getState().signOut()
  }
}