import { Link } from "react-router-dom"
import { useQuery } from "@tanstack/react-query"
import { bookApi } from "@/api/books"
import { BookCard } from "@/components/shared/BookCard"
import { Button } from "@/components/ui/button"

/** Trang chủ công khai (R3): giới thiệu + 4 sách gợi ý lấy từ GET /books. */
export default function HomePage() {
  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ["featured-books"],
    queryFn: () => bookApi.list({ pageSize: 4, sort: "title" }),
  })

  return (
    <div className="space-y-8">
      <section className="rounded-2xl border border-slate-200 bg-white p-6 sm:p-10">
        <p className="text-sm font-medium text-primary">Thư viện UniLib</p>
        <h1 className="mt-2 text-2xl font-bold tracking-tight text-slate-900 sm:text-3xl">
          Tìm sách, xem bản sẵn sàng và mượn tại quầy
        </h1>
        <p className="mt-3 max-w-xl text-sm text-slate-600">
          Mỗi bạn đọc giữ tối đa 5 cuốn; thẻ QR có thời hạn 12 tháng. Thủ thư quản
          lý đầu sách, bản sao vật lý và phiếu nhập kho ngay trên hệ thống.
        </p>
        <div className="mt-5">
          <Link to="/books">
            <Button>Tìm kiếm sách</Button>
          </Link>
        </div>
      </section>

      <section>
        <div className="mb-3 flex items-center justify-between">
          <h2 className="text-lg font-semibold text-slate-900">Sách gợi ý</h2>
          <Link to="/books" className="text-sm font-medium text-primary hover:underline">
            Xem tất cả
          </Link>
        </div>

        {isLoading && (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            {Array.from({ length: 4 }).map((_, i) => (
              <div
                key={i}
                className="h-32 animate-pulse rounded-xl border border-slate-200 bg-slate-100"
              />
            ))}
          </div>
        )}

        {isError && (
          <div className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">
            Chưa tải được sách gợi ý. Kiểm tra API rồi thử lại.
            <Button
              variant="outline"
              size="sm"
              className="ml-3"
              onClick={() => refetch()}
            >
              Thử lại
            </Button>
          </div>
        )}

        {!isLoading && !isError && (
          <>
            {(data?.Items ?? []).length === 0 ? (
              <p className="rounded-xl border border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500">
                Thư viện chưa có sách trong danh mục.
              </p>
            ) : (
              <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                {(data?.Items ?? []).map((book) => (
                  <BookCard key={book.Id} book={book} />
                ))}
              </div>
            )}
          </>
        )}
      </section>
    </div>
  )
}
