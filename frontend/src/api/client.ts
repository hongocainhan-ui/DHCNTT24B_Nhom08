import axios, { AxiosError, type InternalAxiosRequestConfig } from "axios"

/**
 * axiosClient dung chung cho nhom (R3 cua Diem My dung nen, cac thanh vien import lai).
 * - Gan Bearer token vao moi request.
 * - 401: thu lam moi token mot lan (silent refresh) roi gui lai request;
 *   neu khong refresh duoc thi xoa phien va dua ve trang dang nhap.
 */

const baseURL =
  import.meta.env.VITE_API_URL ?? "http://localhost:5058/api/v1"

export const TOKEN_KEY = "unilib.token"
export const REFRESH_TOKEN_KEY = "unilib.refreshToken"
export const ROLE_KEY = "unilib.role"
/** Chỉ dùng khi `npm run dev`: mã người dùng giả lập, gửi qua header X-Dev-User (xem CurrentUser.cs). */
export const DEV_USER_KEY = "unilib.devUser"

export class ApiError extends Error {
  status: number
  code?: string

  constructor(status: number, message: string, code?: string) {
    super(message)
    this.name = "ApiError"
    this.status = status
    this.code = code
  }
}

export const apiClient = axios.create({
  baseURL,
  timeout: 15_000,
  headers: { "Content-Type": "application/json" },
})

apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem(TOKEN_KEY)
  if (token) config.headers.Authorization = `Bearer ${token}`
  if (import.meta.env.DEV) {
    const devUser = localStorage.getItem(DEV_USER_KEY)
    if (devUser) config.headers["X-Dev-User"] = devUser
  }
  return config
})

interface ProblemBody {
  title?: string
  detail?: string
  code?: string
}

function clearSessionAndRedirect() {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem(REFRESH_TOKEN_KEY)
  localStorage.removeItem(ROLE_KEY)
  localStorage.removeItem(DEV_USER_KEY)
  if (!window.location.pathname.startsWith("/login")) {
    window.location.assign("/login")
  }
}

/**
 * R6 (the QR + dang nhap, ban Kim Ngan) se cung cap endpoint lam moi token.
 * Khi endpoint co that: chinh URL duoi day va ten field response cho khop API.
 * Cho goi API khong phai sua. Hien chua co endpoint => tra null, interceptor
 * roi ve hanh vi an toan: xoa phien va dua ve /login.
 */
let refreshPromise: Promise<string | null> | null = null

async function tryRefresh(): Promise<string | null> {
  const refreshToken = localStorage.getItem(REFRESH_TOKEN_KEY)
  if (!refreshToken) return null

  try {
    const res = await axios.post<{
      accessToken?: string
      token?: string
      refreshToken?: string
    }>(
      `${baseURL}/auth/refresh`,
      { refreshToken },
      { headers: { "Content-Type": "application/json" }, timeout: 8_000 },
    )
    const accessToken = res.data.accessToken ?? res.data.token
    if (!accessToken) return null

    localStorage.setItem(TOKEN_KEY, accessToken)
    if (res.data.refreshToken) {
      localStorage.setItem(REFRESH_TOKEN_KEY, res.data.refreshToken)
    }
    return accessToken
  } catch {
    return null
  }
}

interface RetryConfig extends InternalAxiosRequestConfig {
  _retried?: boolean
}

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError<ProblemBody>) => {
    const status = error.response?.status ?? 0
    const original = error.config as RetryConfig | undefined
    const isRefreshCall = original?.url?.includes("/auth/refresh") ?? false

    if (status === 401 && original && !original._retried && !isRefreshCall) {
      original._retried = true
      refreshPromise ??= tryRefresh()
      const token = await refreshPromise
      refreshPromise = null

      if (token) {
        original.headers.Authorization = `Bearer ${token}`
        return apiClient(original)
      }
      clearSessionAndRedirect()
    } else if (status === 401) {
      clearSessionAndRedirect()
    }

    const body = error.response?.data
    throw new ApiError(
      status,
      body?.detail ?? body?.title ?? error.message ?? "Loi ket noi may chu",
      body?.code,
    )
  },
)