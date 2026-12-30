import { BookOpen } from "lucide-react"
import { Link } from "react-router-dom"
import type { BookListItemDto } from "@/api/books"
import { StatusBadge } from "@/components/shared/StatusBadge"
import { coverOf } from "@/lib/covers"

/**
 * Thẻ sách dùng chung ở trang chủ và trang tìm kiếm (R3).
 * Bìa sách nằm trên, thông tin nằm dưới trên nền trắng để chữ không đè lên ảnh.
 * Cả thẻ là một link dẫn sang trang chi tiết /books/:id (trang làm ở Ngày 4).
 */
export function BookCard({ book }: { book: BookListItemDto }) {
  const cover = coverOf(book)

  return (
    <Link
      to={`/books/${book.Id}`}
      className="group flex flex-col overflow-hidden rounded-xl bg-white shadow-md shadow-sky-950/15 transition duration-200 hover:shadow-xl hover:shadow-sky-950/25 focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-primary motion-safe:hover:-translate-y-1"
    >
      <div className="aspect-6/5 overflow-hidden bg-[#0069ad]">
        {cover ? (
          <img
            src={cover.src}
            alt=""
            loading="lazy"
            className="size-full object-cover transition-transform duration-300 motion-safe:group-hover:scale-105"
            style={{ objectPosition: cover.position }}
          />
        ) : (
          <div className="flex size-full items-center justify-center text-white/70">
            <BookOpen className="size-12" />
          </div>
        )}
      </div>

      <div className="flex flex-1 flex-col p-3 sm:p-4">
        <h3 className="line-clamp-2 leading-snug font-semibold text-slate-900 group-hover:text-primary">
          {book.Title}
        </h3>
        <p className="mt-1 text-xs text-slate-600">
          {book.Code} · {book.CategoryName}
        </p>

        <div className="mt-auto flex flex-wrap items-center justify-between gap-2 pt-3">
          <StatusBadge value={book.AvailableQty > 0 ? "Available" : "Borrowed"} />
          <span className="text-xs font-medium text-slate-700">Còn {book.AvailableQty} cuốn</span>
        </div>
      </div>
    </Link>
  )
}
