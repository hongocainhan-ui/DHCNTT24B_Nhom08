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
      <section className="rounded-2xl border-b-6 border-[#db261e] bg-linear-to-br from-[#0079be] to-[#005a9c] p-5 text-white shadow-lg shadow-sky-950/20 sm:p-7">
        <h1 className="text-2xl font-bold tracking-tight">Tìm kiếm sách</h1>
        <form onSubmit={handleSubmit} className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <Input
            className="h-10 border-white bg-white text-slate-900 placeholder:text-slate-500"
            placeholder="Tìm theo tên, mã hoặc ISBN…"
            value={draft.q}
            onChange={(e) => setDraft({ ...draft, q: e.target.value })}
          />
          <select
            className="h-10 rounded-lg border border-white bg-white px-3 text-sm text-slate-800"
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
            className="h-10 rounded-lg border border-white bg-white px-3 text-sm text-slate-800"
            value={draft.sort}
            onChange={(e) => setDraft({ ...draft, sort: e.target.value })}
          >
            <option value="title">Sắp xếp: Tên A → Z</option>
            <option value="newest">Mới thêm trước</option>
          </select>
          <label className="flex items-center gap-2 text-sm text-white">
            <input
              type="checkbox"
              className="size-4"
              checked={draft.available}
              onChange={(e) => setDraft({ ...draft, available: e.target.checked })}
            />
            Chỉ còn sách sẵn sàng
          </label>
          <div className="flex gap-2 sm:col-span-2 lg:col-span-4">
            <Button type="submit" className="h-10 bg-white px-5 text-[#005a9c] hover:bg-sky-50">Tìm kiếm</Button>
            <Button
              type="button"
              variant="outline"
              className="h-10 border-white/60 bg-transparent px-4 text-white hover:bg-white/15 hover:text-white"
              onClick={handleReset}
            >
              Đặt lại
            </Button>
          </div>
        </form>
      </section>

      {isLoading && (
        <div className="grid grid-cols-2 gap-3 sm:gap-5 lg:grid-cols-4">
          {Array.from({ length: PAGE_SIZE }, (_, i) => (
            <div
              key={i}
              className="aspect-3/4 animate-pulse rounded-xl border border-slate-200 bg-slate-100"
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
          <p className="text-sm font-medium text-slate-800">
            Tìm thấy {data?.TotalItems ?? items.length} đầu sách.
          </p>
          <div className="grid grid-cols-2 gap-3 sm:gap-5 lg:grid-cols-4">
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
