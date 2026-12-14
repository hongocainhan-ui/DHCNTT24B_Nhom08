import { Navigate, Outlet } from "react-router-dom"
import { ROLE_KEY, TOKEN_KEY } from "@/api/client"

/**
 * Route guard phân quyền (chuẩn bị cho trang đăng nhập R6).
 * Hiện đọc token tạm trong localStorage; khi có useAuthStore (Zustand),
 * các thành viên chỉ cần thay thân hàm, không đổi cách dùng ở App.tsx.
 */

function hasToken() {
  return Boolean(localStorage.getItem(TOKEN_KEY))
}

function currentRole() {
  return localStorage.getItem(ROLE_KEY)
}

/** Trang công khai: không chặn. */
export function PublicRoute() {
  return <Outlet />
}

/** Trang của bạn đọc (/my/*): chưa đăng nhập thì đưa về /login. */
export function ReaderRoute() {
  return hasToken() ? <Outlet /> : <Navigate to="/login" replace />
}

/** Trang thủ thư / quản trị (/desk/*, /admin/*): cần vai trò Librarian hoặc Admin. */
export function StaffRoute() {
  const role = currentRole()
  const allowed = role === "Librarian" || role === "Admin"
  return hasToken() && allowed ? <Outlet /> : <Navigate to="/login" replace />
}
