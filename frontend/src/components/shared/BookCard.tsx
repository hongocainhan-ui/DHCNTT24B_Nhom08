import { Link } from "react-router-dom"
import type { BookListItemDto } from "@/api/books"
import { StatusBadge } from "@/components/shared/StatusBadge"

/**
 * Thẻ sách dùng chung ở trang chủ và trang tìm kiếm (R3).
 * Cả thẻ là một link dẫn sang trang chi tiết /books/:id (trang làm ở Ngày 4).
 */
export function BookCard({ book }: { book: BookListItemDto }) {
  return (
    <Link
      to={`/books/${book.Id}`}
      className="group flex flex-col rounded-xl border border-slate-200 bg-white p-4 transition hover:border-primary/40 hover:shadow-sm"
    >
      <h3 className="font-semibold leading-snug text-slate-900 line-clamp-2 group-hover:text-primary">
        {book.Title}
      </h3>
      <p className="mt-1 text-xs text-slate-500">
        {book.Code} · {book.CategoryName}
      </p>

      <div className="mt-3 flex items-center justify-between gap-2">
        {book.AvailableQty > 0 ? (
          <StatusBadge value="Available" />
        ) : (
          <StatusBadge value="Borrowed" />
        )}
        <span className="text-xs text-slate-500">Còn {book.AvailableQty} cuốn</span>
      </div>
    </Link>
  )
}
