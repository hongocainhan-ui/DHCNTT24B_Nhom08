import { BrowserRouter, Route, Routes } from "react-router-dom"
import { AdminLayout } from "@/layouts/AdminLayout"
import { MainLayout } from "@/layouts/MainLayout"
import { PublicRoute, ReaderRoute, StaffRoute } from "@/routes/guards"
import HomePage from "@/features/catalog/HomePage"
import SearchPage from "@/features/catalog/SearchPage"
import BookDetailPage from "@/features/catalog/BookDetailPage"
import { DevLogin } from "@/features/auth/DevLogin"
import CheckoutPage from "@/features/desk-checkout/CheckoutPage"
import ReturnPage from "@/features/desk-return/ReturnPage"
import FinesDeskPage from "@/features/fines/FinesDeskPage"
import MyFinesPage from "@/features/fines/MyFinesPage"
import CartPage from "@/features/my-loans/CartPage"
import MyLoansPage from "@/features/my-loans/MyLoansPage"

/** Trang giữ chỗ cho phần của các thành viên còn lại; thay dần theo tiến độ nhóm. */
function Placeholder({ title }: { title: string }) {
  return (
    <div className="rounded-xl border border-slate-200 bg-white p-6">
      <h1 className="text-xl font-bold text-slate-900">{title}</h1>
      <p className="mt-1 text-sm text-slate-600">
        Trang đang được phát triển theo nhóm chức năng.
      </p>
    </div>
  )
}

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        {/* Công khai: trang chủ, tìm kiếm, chi tiết sách, đăng nhập */}
        <Route element={<PublicRoute />}>
          <Route element={<MainLayout />}>
            <Route path="/" element={<HomePage />} />
            <Route path="/books" element={<SearchPage />} />
            <Route path="/books/:id" element={<BookDetailPage />} />
            <Route
              path="/login"
              element={import.meta.env.DEV ? <DevLogin /> : <Placeholder title="Đăng nhập" />}
            />
          </Route>
        </Route>

        {/* Bạn đọc: thẻ, sách đang mượn, tiền phạt */}
        <Route element={<ReaderRoute />}>
          <Route element={<MainLayout />}>
            <Route path="/my/card" element={<Placeholder title="Thẻ của tôi" />} />
            <Route path="/my/loans" element={<MyLoansPage />} />
            <Route path="/my/cart" element={<CartPage />} />
            <Route path="/my/fines" element={<MyFinesPage />} />
          </Route>
        </Route>

        {/* Thủ thư / quản trị: quầy lưu thông, quản lý thư viện, cấu hình */}
        <Route element={<StaffRoute />}>
          <Route element={<AdminLayout />}>
            <Route path="/desk/checkout" element={<CheckoutPage />} />
            <Route path="/desk/return" element={<ReturnPage />} />
            <Route path="/desk/fines" element={<FinesDeskPage />} />
            <Route path="/admin/readers" element={<Placeholder title="Bạn đọc & Thẻ" />} />
            <Route path="/admin/books" element={<Placeholder title="Quản lý đầu sách" />} />
            <Route path="/admin/copies" element={<Placeholder title="Quản lý bản sao & Nhãn" />} />
            <Route path="/admin/categories" element={<Placeholder title="Quản lý danh mục" />} />
            <Route path="/admin/stock" element={<Placeholder title="Phiếu nhập / Thanh lý" />} />
            <Route path="/admin/dashboard" element={<Placeholder title="Thống kê" />} />
            <Route path="/admin/staff" element={<Placeholder title="Tài khoản thủ thư" />} />
            <Route path="/admin/configs" element={<Placeholder title="Cấu hình hệ thống" />} />
          </Route>
        </Route>
      </Routes>
    </BrowserRouter>
  )
}
