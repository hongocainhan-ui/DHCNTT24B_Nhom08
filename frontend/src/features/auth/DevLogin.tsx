import { DEV_USER_KEY, ROLE_KEY, TOKEN_KEY } from "@/api/client"
import { Button } from "@/components/ui/button"

const USERS = [
  { code: "TT001", role: "Librarian", note: "Thủ thư" },
  { code: "SV001", role: "Reader", note: "Chưa mượn gì" },
  { code: "SV002", role: "Reader", note: "Đang giữ 4 cuốn" },
  { code: "SV003", role: "Reader", note: "Có sách quá hạn" },
  { code: "SV005", role: "Reader", note: "Còn nợ phạt" },
]

function signInAs(code: string, role: string) {
  localStorage.setItem(TOKEN_KEY, "dev")
  localStorage.setItem(ROLE_KEY, role)
  localStorage.setItem(DEV_USER_KEY, code)
  sessionStorage.clear()
  window.location.assign(role === "Reader" ? "/my/loans" : "/desk/checkout")
}

/**
 * TẠM, chỉ hiện khi `npm run dev`: chọn tài khoản mẫu (header X-Dev-User) để thử các trang cần đăng nhập.
 * Xóa file này khi trang đăng nhập thật của Kim Ngân xong.
 */
export function DevLogin() {
  return (
    <section className="mx-auto max-w-md rounded-xl border border-amber-200 bg-white p-6">
      <h1 className="text-xl font-bold text-slate-900">Đăng nhập thử</h1>
      <p className="mt-1 text-sm text-slate-600">
        Chỉ có khi chạy trên máy, dùng tạm đến khi có trang đăng nhập thật.
      </p>
      <div className="mt-4 grid gap-2">
        {USERS.map((user) => (
          <Button
            key={user.code}
            variant="outline"
            className="h-10 justify-between px-3"
            onClick={() => signInAs(user.code, user.role)}
          >
            <span className="font-mono">{user.code}</span>
            <span className="text-slate-500">{user.note}</span>
          </Button>
        ))}
      </div>
    </section>
  )
}
