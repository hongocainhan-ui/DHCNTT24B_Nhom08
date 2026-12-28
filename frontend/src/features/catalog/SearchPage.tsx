import { useState, type FormEvent } from "react"
import { useQuery } from "@tanstack/react-query"
import { BookCard } from "@/components/shared/BookCard"
import { Pagination } from "@/components/shared/Pagination"
import { Input } from "@/components/ui/input"
import { Button } from "@/components/ui/button"
import { bookApi } from "@/api/books"

interface Filters {
  q: string
  categoryId: string
  available: boolean
  sort: string
}

const EMPTY_FILTERS: Filters = { q: "", categoryId: "", available: false, sort: "title" }
const PAGE_SIZE = 12

/**
 * Trang Tìm kiếm công khai (R3, Ngày 15): tìm theo tên/mã/ISBN, lọc thể loại,
 * lọc chỉ còn sách sẵn sàng, sắp xếp, phân trang; dùng lại BookCard + Pagination.
 */
export default function SearchPage() {
  const [draft, setDraft] = useState<Filters>(EMPTY_FILTERS)
  const [applied, setApplied] = useState<Filters>(EMPTY_FILTERS)
  const [page, setPage] = useState(1)

  const { data: categories } = useQuery({
    queryKey: ["book-categories"],
    queryFn: () => bookApi.categories(),
  })

  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ["books", applied, page],
    queryFn: () =>
      bookApi.list({
        q: applied.q || undefined,
        categoryId: applied.categoryId || undefined,
        available: applied.available || undefined,
        sort: applied.sort,
        page,
        pageSize: PAGE_SIZE,
      }),
  })

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setPage(1)
    setApplied(draft)
  }

  function handleReset() {
    setDraft(EMPTY_FILTERS)
    setPage(1)
    setApplied(EMPTY_FILTERS)
  }

  const items = data?.Items ?? []

  return (
    <div className="space-y-6">
      <section className="rounded-2xl border border-slate-200 bg-white p-5 sm:p-6">
        <h1 className="text-lg font-semibold text-slate-900">Tìm kiếm sách</h1>
        <form onSubmit={handleSubmit} className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <Input
            placeholder="Tìm theo tên, mã hoặc ISBN…"
            value={draft.q}
            onChange={(e) => setDraft({ ...draft, q: e.target.value })}
          />
          <select
            className="h-9 rounded-md border border-slate-200 bg-white px-3 text-sm text-slate-700"
            value={draft.categoryId}
            onChange={(e) => setDraft({ ...draft, categoryId: e.target.value })}
          >
            <option value="">Tất cả thể loại</option>
            {(categories ?? []).map((c) => (
              <option key={c.Id} value={c.Id}>
                {c.Name}
              </option>
            ))}
          </select>
          <select
            className="h-9 rounded-md border border-slate-200 bg-white px-3 text-sm text-slate-700"
            value={draft.sort}
            onChange={(e) => setDraft({ ...draft, sort: e.target.value })}
          >
            <option value="title">Sắp xếp: Tên A → Z</option>
            <option value="newest">Mới thêm trước</option>
          </select>
          <label className="flex items-center gap-2 text-sm text-slate-600">
            <input
              type="checkbox"
              className="size-4"
              checked={draft.available}
              onChange={(e) => setDraft({ ...draft, available: e.target.checked })}
            />
            Chỉ còn sách sẵn sàng
          </label>
          <div className="flex gap-2 sm:col-span-2 lg:col-span-4">
            <Button type="submit">Tìm kiếm</Button>
            <Button type="button" variant="outline" onClick={handleReset}>
              Đặt lại
            </Button>
          </div>
        </form>
      </section>

      {isLoading && (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {Array.from({ length: PAGE_SIZE }, (_, i) => (
            <div
              key={i}
              className="h-32 animate-pulse rounded-xl border border-slate-200 bg-slate-100"
            />
          ))}
        </div>
      )}

      {isError && !isLoading && (
        <div className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">
          Không tải được danh sách sách. Kiểm tra API rồi thử lại.
          <Button variant="outline" size="sm" className="ml-3" onClick={() => refetch()}>
            Thử lại
          </Button>
        </div>
      )}

      {!isLoading && !isError && items.length === 0 && (
        <div className="rounded-xl border border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500">
          Không tìm thấy sách phù hợp với bộ lọc.
        </div>
      )}

      {!isLoading && !isError && items.length > 0 && (
        <>
          <p className="text-sm text-slate-500">
            Tìm thấy {data?.TotalItems ?? items.length} đầu sách.
          </p>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            {items.map((book) => (
              <BookCard key={book.Id} book={book} />
            ))}
          </div>
          <Pagination
            page={page}
            totalPages={data?.TotalPages ?? 1}
            onPageChange={setPage}
          />
        </>
      )}
    </div>
  )
}
