import { useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router-dom'
import { BookOpen, LogIn, Menu, ShieldCheck, X } from 'lucide-react'
import { buttonVariants } from '@/components/ui/button'
import { cn } from '@/lib/utils'

const publicNav = [
  { to: '/', label: 'Trang chủ' },
  { to: '/books', label: 'Tìm kiếm sách' },
]

const readerNav = [
  { to: '/my/card', label: 'Thẻ của tôi' },
  { to: '/my/loans', label: 'Sách đang mượn' },
  { to: '/my/fines', label: 'Tiền phạt' },
  { to: '/my/cart', label: 'Giỏ mượn' },
]

export function MainLayout() {
  const [mobileOpen, setMobileOpen] = useState(false)

  const linkClass = ({ isActive }: { isActive: boolean }) =>
    cn(
      'rounded-md px-3 py-2 text-sm font-medium whitespace-nowrap transition-colors',
      isActive
        ? 'bg-primary/10 text-primary'
        : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900'
    )

  return (
    <div className="relative isolate flex min-h-screen flex-col bg-slate-50 text-slate-900">
      <div
        aria-hidden="true"
        className="pointer-events-none fixed inset-0 -z-10 bg-[url(/backgrounds/thu-vien-nen-sang.webp)] bg-cover bg-left lg:bg-center"
      />
      <header className="sticky top-0 z-30 border-b border-slate-200 bg-white">
        <div className="mx-auto flex h-16 max-w-7xl items-center justify-between px-4 sm:px-6">
          <Link to="/" className="flex items-center gap-2 font-bold text-primary">
            <BookOpen className="size-6" />
            <span className="text-lg tracking-tight">UniLib</span>
          </Link>

          <nav className="hidden items-center gap-1 lg:flex">
            {publicNav.map((item) => (
              <NavLink key={item.to} to={item.to} end={item.to === '/'} className={linkClass}>
                {item.label}
              </NavLink>
            ))}
            {readerNav.map((item) => (
              <NavLink key={item.to} to={item.to} className={linkClass}>
                {item.label}
              </NavLink>
            ))}
          </nav>

          <div className="hidden items-center gap-2 lg:flex">
            <Link
              to="/desk/checkout"
              className={buttonVariants({ variant: 'outline', size: 'sm' })}
            >
              <ShieldCheck className="size-4" />
              Khu vực Thủ thư
            </Link>
            <Link to="/login" className={buttonVariants({ size: 'sm' })}>
              <LogIn className="size-4" />
              Đăng nhập
            </Link>
          </div>

          <button
            type="button"
            aria-label="Mở menu"
            className="rounded-md p-2 text-slate-600 hover:bg-slate-100 lg:hidden"
            onClick={() => setMobileOpen((prev) => !prev)}
          >
            {mobileOpen ? <X className="size-5" /> : <Menu className="size-5" />}
          </button>
        </div>

        {mobileOpen && (
          <div className="border-t border-slate-200 bg-white px-4 py-3 lg:hidden">
            <div className="flex flex-col gap-1">
              {[...publicNav, ...readerNav].map((item) => (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.to === '/'}
                  className={linkClass}
                  onClick={() => setMobileOpen(false)}
                >
                  {item.label}
                </NavLink>
              ))}
              <div className="mt-2 flex flex-col gap-2 border-t border-slate-100 pt-2">
                <Link
                  to="/desk/checkout"
                  className={buttonVariants({ variant: 'outline', size: 'sm' })}
                  onClick={() => setMobileOpen(false)}
                >
                  Khu vực Thủ thư
                </Link>
                <Link
                  to="/login"
                  className={buttonVariants({ size: 'sm' })}
                  onClick={() => setMobileOpen(false)}
                >
                  Đăng nhập
                </Link>
              </div>
            </div>
          </div>
        )}
      </header>

      <main className="mx-auto w-full max-w-7xl flex-1 px-4 py-6 sm:px-6">
        <Outlet />
      </main>

      <footer className="border-t border-slate-200 bg-white text-sm text-slate-600">
        <div className="mx-auto flex max-w-7xl flex-col gap-2 px-4 py-6 sm:flex-row sm:items-center sm:justify-between sm:px-6">
          <div>
            <p className="font-semibold text-slate-900">Thư viện UniLib</p>
            <p>Giờ mở cửa: Thứ 2 – Thứ 7 (07:30 – 20:00)</p>
          </div>
          <div className="sm:text-right">
            <p>Email: thuvien@unilib.edu.vn • SĐT: (028) 3800 1234</p>
            <p>Phòng A1.01, Khu học tập trung tâm</p>
          </div>
        </div>
      </footer>
    </div>
  )
}
