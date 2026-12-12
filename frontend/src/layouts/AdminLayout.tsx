import { useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router-dom'
import {
  ArrowLeft,
  BookMarked,
  Copy,
  FolderTree,
  LayoutDashboard,
  Menu,
  PackagePlus,
  RotateCcw,
  ScanLine,
  Settings,
  Users,
  Wallet,
  X,
} from 'lucide-react'
import { cn } from '@/lib/utils'

const menuGroups = [
  {
    title: 'Quầy lưu thông',
    items: [
      { to: '/desk/checkout', label: 'Quầy mượn', icon: ScanLine },
      { to: '/desk/return', label: 'Quầy trả', icon: RotateCcw },
      { to: '/desk/fines', label: 'Thu phạt', icon: Wallet },
    ],
  },
  {
    title: 'Quản lý thư viện',
    items: [
      { to: '/admin/readers', label: 'Bạn đọc & Thẻ', icon: Users },
      { to: '/admin/books', label: 'Đầu sách', icon: BookMarked },
      { to: '/admin/copies', label: 'Bản sao & Nhãn', icon: Copy },
      { to: '/admin/categories', label: 'Danh mục', icon: FolderTree },
      { to: '/admin/stock', label: 'Phiếu nhập / Thanh lý', icon: PackagePlus },
      { to: '/admin/dashboard', label: 'Thống kê', icon: LayoutDashboard },
    ],
  },
  {
    title: 'Quản trị hệ thống',
    items: [
      { to: '/admin/staff', label: 'Tài khoản thủ thư', icon: Users },
      { to: '/admin/configs', label: 'Cấu hình', icon: Settings },
    ],
  },
]

export function AdminLayout() {
  const [sidebarOpen, setSidebarOpen] = useState(false)

  const navClass = ({ isActive }: { isActive: boolean }) =>
    cn(
      'flex items-center gap-2.5 rounded-lg px-3 py-2 text-sm font-medium transition-colors',
      isActive
        ? 'bg-primary text-primary-foreground'
        : 'text-slate-700 hover:bg-slate-100'
    )

  const sidebarContent = (
    <div className="flex h-full flex-col gap-5 p-4">
      <div className="flex items-center justify-between border-b border-slate-200 pb-3">
        <span className="text-base font-bold text-primary">UniLib Quản trị</span>
        <button
          type="button"
          className="rounded-md p-1 text-slate-500 hover:bg-slate-100 lg:hidden"
          onClick={() => setSidebarOpen(false)}
        >
          <X className="size-5" />
        </button>
      </div>

      <nav className="flex-1 space-y-5 overflow-y-auto">
        {menuGroups.map((group) => (
          <div key={group.title} className="space-y-1">
            <p className="px-3 text-xs font-semibold tracking-wider text-slate-400 uppercase">
              {group.title}
            </p>
            {group.items.map((item) => {
              const Icon = item.icon
              return (
                <NavLink
                  key={item.to}
                  to={item.to}
                  className={navClass}
                  onClick={() => setSidebarOpen(false)}
                >
                  <Icon className="size-4 shrink-0" />
                  <span>{item.label}</span>
                </NavLink>
              )
            })}
          </div>
        ))}
      </nav>

      <Link
        to="/"
        className="flex items-center gap-2 rounded-lg border border-slate-200 px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-100"
      >
        <ArrowLeft className="size-4" />
        Về trang bạn đọc
      </Link>
    </div>
  )

  return (
    <div className="flex min-h-screen bg-slate-50 text-slate-900">
      <aside className="hidden w-64 shrink-0 border-r border-slate-200 bg-white lg:block">
        {sidebarContent}
      </aside>

      {sidebarOpen && (
        <div className="fixed inset-0 z-40 flex lg:hidden">
          <div
            className="fixed inset-0 bg-slate-900/40"
            onClick={() => setSidebarOpen(false)}
          />
          <aside className="relative z-50 w-64 bg-white shadow-xl">
            {sidebarContent}
          </aside>
        </div>
      )}

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex h-14 items-center justify-between border-b border-slate-200 bg-white px-4 sm:px-6">
          <div className="flex items-center gap-3">
            <button
              type="button"
              aria-label="Mở menu quản trị"
              className="rounded-md p-1.5 text-slate-600 hover:bg-slate-100 lg:hidden"
              onClick={() => setSidebarOpen(true)}
            >
              <Menu className="size-5" />
            </button>
            <span className="text-sm font-medium text-slate-600">
              Bảng điều khiển Thủ thư / Quản trị
            </span>
          </div>
          <span className="text-xs text-slate-500">UniLib v2.1</span>
        </header>

        <main className="flex-1 p-4 sm:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}