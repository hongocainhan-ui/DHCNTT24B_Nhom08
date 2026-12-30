import { Link } from "react-router-dom"
import { useQuery } from "@tanstack/react-query"
import { bookApi } from "@/api/books"
import { HeroScene } from "@/features/catalog/mascot/HeroScene"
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
      <section className="relative isolate overflow-hidden rounded-2xl bg-[#0069ad] text-white lg:flex lg:min-h-[460px] lg:items-center">
        {/* Màn hình nhỏ: ảnh nằm trên chữ. Từ lg: ảnh phủ kín, chữ nằm ở mảng xanh bên trái. */}
        <HeroScene />
        <div className="p-6 sm:p-10 lg:w-[39%] lg:pr-0">
          <p className="text-sm font-medium text-white">Thư viện UniLib</p>
          <h1 className="mt-2 text-2xl font-bold tracking-tight text-balance sm:text-3xl">
            Tìm sách, xem bản sẵn sàng và mượn tại quầy
          </h1>
          <p className="mt-3 max-w-xl text-sm text-white">
            Mỗi bạn đọc giữ tối đa 5 cuốn; thẻ QR có thời hạn 12 tháng. Thủ thư quản
            lý đầu sách, bản sao vật lý và phiếu nhập kho ngay trên hệ thống.
          </p>
          <div className="mt-5">
            <Link to="/books">
              <Button className="bg-white text-[#005a9c] hover:bg-sky-50">Tìm kiếm sách</Button>
            </Link>
          </div>
        </div>
      </section>

      <section>
        <div className="mb-3 flex items-center justify-between">
          <h2 className="text-lg font-semibold text-slate-900">Sách gợi ý</h2>
          <Link to="/books" className="text-sm font-medium text-[#00457a] hover:underline">
            Xem tất cả
          </Link>
        </div>

        {isLoading && (
          <div className="grid grid-cols-2 gap-3 sm:gap-5 lg:grid-cols-4">
            {Array.from({ length: 4 }).map((_, i) => (
              <div
                key={i}
                className="aspect-3/4 animate-pulse rounded-xl border border-slate-200 bg-slate-100"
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
              <div className="grid grid-cols-2 gap-3 sm:gap-5 lg:grid-cols-4">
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
