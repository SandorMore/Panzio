import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios'

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? 'https://localhost:7192/api',
  withCredentials: true,
  timeout: 10_000,
  headers: { Accept: 'application/json' },
})

let csrfToken: string | null = null
let csrfRequest: Promise<string> | null = null
let refreshRequest: Promise<void> | null = null

export function clearCsrfToken() {
  csrfToken = null
  csrfRequest = null
}

export async function getCsrfToken() {
  if (csrfToken) return csrfToken
  if (!csrfRequest) {
    csrfRequest = api.get<{ requestToken: string }>('/auth/csrf')
      .then(({ data }) => {
        csrfToken = data.requestToken
        return data.requestToken
      })
      .finally(() => {
        csrfRequest = null
      })
  }
  return csrfRequest
}

api.interceptors.request.use(async (config: InternalAxiosRequestConfig) => {
  const method = config.method?.toLowerCase()
  if (method && ['post', 'put', 'patch', 'delete'].includes(method)) {
    config.headers.set('X-CSRF-TOKEN', await getCsrfToken())
  }
  return config
})

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const config = error.config as (InternalAxiosRequestConfig & { _retried?: boolean }) | undefined
    const url = config?.url ?? ''
    const isAuthRequest = url.startsWith('/auth/')
    if (error.response?.status !== 401 || !config || config._retried || isAuthRequest) {
      return Promise.reject(error)
    }

    config._retried = true
    try {
      if (!refreshRequest) {
        refreshRequest = api.post('/auth/refresh').then(() => undefined).finally(() => {
          refreshRequest = null
        })
      }
      await refreshRequest
      return api(config)
    } catch (refreshError) {
      clearCsrfToken()
      window.dispatchEvent(new Event('panzio:session-expired'))
      return Promise.reject(refreshError)
    }
  },
)

export default api

export function getApiError(error: unknown, fallback: string) {
  if (axios.isAxiosError(error)) {
    const responseData = error.response?.data
    if (typeof responseData === 'string' && responseData.trim()) return responseData
    if (responseData && typeof responseData === 'object') {
      const data = responseData as { detail?: string; title?: string; errors?: Record<string, string[]> }
      const validationMessage = data.errors ? Object.values(data.errors).flat().find(Boolean) : undefined
      return data.detail ?? validationMessage ?? data.title ?? fallback
    }
  }
  return fallback
}

export function getApiStatus(error: unknown) {
  return axios.isAxiosError(error) ? error.response?.status : undefined
}

export interface ApiConfig extends InternalAxiosRequestConfig {
  _retried?: boolean
}
