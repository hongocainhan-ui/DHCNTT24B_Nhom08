import axios, { type AxiosError } from "axios"

/**
 * axiosClient dùng chung cho nhóm (R3 của Diễm My dựng nền, các thành viên import lại).
 * - Gắn Bearer token vào mọi request.
 * - Gặp 401 thì xóa token và đưa về trang đăng nhập; khi API refresh-token
 *   của phần R6 sẵn sàng, bổ sung logic làm mới token ở interceptor.
 */

const baseURL =
  import.meta.env.VITE_API_URL ?? "http://localhost:5058/api/v1"

export const TOKEN_KEY = "unilib.token"
export const ROLE_KEY = "unilib.role"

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
  return config
})

interface ProblemBody {
  title?: string
  detail?: string
  code?: string
}

apiClient.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ProblemBody>) => {
    const status = error.response?.status ?? 0
    const body = error.response?.data

    if (status === 401) {
      localStorage.removeItem(TOKEN_KEY)
      localStorage.removeItem(ROLE_KEY)
      if (!window.location.pathname.startsWith("/login")) {
        window.location.assign("/login")
      }
    }

    throw new ApiError(
      status,
      body?.detail ?? body?.title ?? error.message ?? "Lỗi kết nối máy chủ",
      body?.code,
    )
  },
)
