import { useState, type FormEvent } from "react"
import { useQuery } from "@tanstack/react-query"
import { Link } from "react-router-dom"
import { bookApi, type BookListItemDto } from "@/api/books"
import { Pagination } from "@/components/shared/Pagination"
import { StatusBadge } from "@/components/shared/StatusBadge"
import { Button, buttonVariants } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table"

interface Filters {
  q: string
  categoryId: string
  availableOnly: boolean
}

const EMPTY_FILTERS: Filters = { q: "", categoryId: "", availableOnly: false }
const PAGE_SIZE = 20

/**
 * Admin: danh mục đầu sách (R3, Day 6).
 * Hiện là bảng đọc dữ liệu từ GET /books; form thêm/sửa/ẩn sẽ gắn khi BE có
 * POST/PATCH /books ở phần CRUD sau.
 */
export default function BooksAdminPage() {
  const [draft, setDraft] = useState<Filters>(EMPTY_FILTERS)
  const [applied, setApplied] = useState<Filters>(EMPTY_FILTERS)
  const [page, setPage] = useState(1)

  const categoriesQuery = useQuery({
    queryKey: ["book-categories"],
    queryFn: () => bookApi.categories(),
  })

  const booksQuery = useQuery({
    queryKey: ["admin-books", applied, page],
    queryFn: () =>
      bookApi.list({
        q: applied.q || undefined,
        categoryId: applied.categoryId || undefined,
        available: applied.availableOnly || undefined,
        sort: "title",
        page,
        pageSize: PAGE_SIZE,
      }),
  })

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setPage(1)
    setApplied(draft)
  }

  function handleReset() {
    setDraft(EMPTY_FILTERS)
    setApplied(EMPTY_FILTERS)
    setPage(1)
  }

  const books = booksQuery.data?.Items ?? []

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold text-slate-900">Quản lý đầu sách</h1>
          <p className="mt-1 text-sm text-slate-600">
            Tra cứu mã sách, thể loại, tình trạng kho và mở chi tiết từng đầu sách.
          </p>
        </div>
        <div className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-xs text-amber-800">
          Chưa có API thêm/sửa; trang dùng để kiểm tra dữ liệu trước khi làm CRUD.
        </div>
      </div>

      <form
        onSubmit={handleSubmit}
        className="grid gap-3 rounded-xl border border-slate-200 bg-white p-4 sm:grid-cols-[1fr_220px_auto]"
      >
        <Input
          placeholder="Tìm mã sách, tiêu đề hoặc ISBN…"
          value={draft.q}
          onChange={(event) => setDraft({ ...draft, q: event.target.value })}
          aria-label="Tìm đầu sách"
        />
        <select
          value={draft.categoryId}
          onChange={(event) => setDraft({ ...draft, categoryId: event.target.value })}
          className="h-8 rounded-lg border border-input bg-white px-2 text-sm outline-none focus-visible:border-ring"
          aria-label="Lọc theo thể loại"
        >
          <option value="">Tất cả thể loại</option>
          {(categoriesQuery.data ?? []).map((category) => (
            <option key={category.Id} value={category.Id}>
              {category.Name}
            </option>
          ))}
        </select>
        <div className="flex gap-2">
          <Button type="submit" size="sm">
            Lọc
          </Button>
          <Button type="button" variant="outline" size="sm" onClick={handleReset}>
            Đặt lại
          </Button>
        </div>
        <label className="flex items-center gap-2 text-sm text-slate-600 sm:col-span-2">
          <input
            type="checkbox"
            checked={draft.availableOnly}
            onChange={(event) => setDraft({ ...draft, availableOnly: event.target.checked })}
            className="size-4"
          />
          Chỉ hiển thị đầu sách còn bản sẵn sàng
        </label>
      </form>

      {booksQuery.isLoading && (
        <div className="space-y-2">
          {Array.from({ length: 6 }).map((_, index) => (
            <div key={index} className="h-12 animate-pulse rounded-lg border border-slate-200 bg-slate-100" />
          ))}
        </div>
      )}

      {booksQuery.isError && !booksQuery.isLoading && (
        <div className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">
          Không tải được danh sách đầu sách. Kiểm tra backend ở cổng 5058 rồi thử lại.
        </div>
      )}

      {!booksQuery.isLoading && !booksQuery.isError && books.length === 0 && (
        <div className="rounded-xl border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500">
          Không có đầu sách khớp bộ lọc.
        </div>
      )}

      {!booksQuery.isLoading && !booksQuery.isError && books.length > 0 && (
        <>
          <p className="text-sm text-slate-500">
            Tổng {booksQuery.data?.TotalItems ?? books.length} đầu sách
          </p>
          <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Mã sách</TableHead>
                  <TableHead>Tiêu đề</TableHead>
                  <TableHead>Thể loại</TableHead>
                  <TableHead>Năm XB</TableHead>
                  <TableHead className="text-right">Giá bìa</TableHead>
                  <TableHead className="text-right">Còn</TableHead>
                  <TableHead className="text-right">Đang mượn</TableHead>
                  <TableHead>Trạng thái</TableHead>
                  <TableHead className="text-right">Thao tác</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {books.map((book) => (
                  <BookRow key={book.Id} book={book} />
                ))}
              </TableBody>
            </Table>
            <Pagination
              page={page}
              totalPages={booksQuery.data?.TotalPages ?? 1}
              onPageChange={setPage}
            />
          </div>
        </>
      )}
    </div>
  )
}

function BookRow({ book }: { book: BookListItemDto }) {
  return (
    <TableRow>
      <TableCell className="font-mono text-xs">{book.Code}</TableCell>
      <TableCell className="max-w-72 truncate font-medium">{book.Title}</TableCell>
      <TableCell>{book.CategoryName}</TableCell>
      <TableCell>{book.PublishYear ?? "—"}</TableCell>
      <TableCell className="text-right">
        {book.CoverPrice.toLocaleString("vi-VN")} đ
      </TableCell>
      <TableCell className="text-right">{book.AvailableQty}</TableCell>
      <TableCell className="text-right">{book.BorrowedQty}</TableCell>
      <TableCell>
        <StatusBadge value={book.AvailableQty > 0 ? "Available" : "Borrowed"} />
      </TableCell>
      <TableCell className="text-right">
        <Link to={`/books/${book.Id}`} className={buttonVariants({ variant: "ghost", size: "sm" })}>
          Chi tiết
        </Link>
      </TableCell>
    </TableRow>
  )
}
