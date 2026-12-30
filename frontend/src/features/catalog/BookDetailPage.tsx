import { Link, useParams } from "react-router-dom"
import { useQuery } from "@tanstack/react-query"
import { StatusBadge } from "@/components/shared/StatusBadge"
import { Button } from "@/components/ui/button"
import { bookApi } from "@/api/books"
import { AddToCartButton } from "@/features/my-loans/AddToCartButton"

/** Nhãn tiếng Việt cho tình trạng vật lý bản sao (CopyCondition). */
const CONDITION_LABELS: Record<string, string> = {
  New: "Mới nguyên",
  Good: "Tốt",
  MinorDamage: "Hư nhẹ",
  HeavyDamage: "Hư nặng",
  Lost: "Mất",
}

/**
 * Trang chi tiết đầu sách công khai (R3, Ngày 16):
 * thông tin đầu sách + danh sách bản sao (mã vạch, trạng thái, tình trạng, kệ).
 */
export default function BookDetailPage() {
  const { id = "" } = useParams()

  const { data, isLoading, isError } = useQuery({
    queryKey: ["book", id],
    queryFn: () => bookApi.getById(id),
    enabled: Boolean(id),
  })

  if (isLoading) {
    return (
      <div className="space-y-4">
        <div className="h-8 w-2/3 animate-pulse rounded-lg bg-slate-100" />
        <div className="h-64 animate-pulse rounded-xl border border-slate-200 bg-slate-100" />
      </div>
    )
  }

  if (isError || !data) {
    return (
      <div className="rounded-xl border border-red-200 bg-red-50 p-6 text-sm text-red-700">
        Không tìm thấy đầu sách này (có thể đã bị ẩn hoặc mã không đúng).
        <Link to="/books">
          <Button variant="outline" size="sm" className="ml-3">
            Về trang tìm kiếm
          </Button>
        </Link>
      </div>
    )
  }

  const available = data.Copies.filter((c) => c.Status === "Available").length
  const borrowed = data.Copies.filter((c) => c.Status === "Borrowed").length

  return (
    <div className="space-y-6">
      <Link to="/books" className="text-sm font-medium text-[#00457a] hover:underline">
        ← Về trang tìm kiếm
      </Link>

      {/* Thông tin đầu sách */}
      <section className="rounded-2xl border border-slate-200 bg-white p-6">
        <h1 className="text-2xl font-bold text-slate-900">{data.Title}</h1>
        <p className="mt-1 text-sm text-slate-500">
          {data.Code}
          {data.CategoryName ? ` · ${data.CategoryName}` : ""}
          {data.PublisherName ? ` · NXB ${data.PublisherName}` : ""}
        </p>

        <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-2 lg:grid-cols-3">
          <div>
            <dt className="text-slate-500">Tác giả</dt>
            <dd>{data.AuthorNames.length ? data.AuthorNames.join(", ") : "—"}</dd>
          </div>
          <div>
            <dt className="text-slate-500">ISBN</dt>
            <dd>{data.Isbn ?? "—"}</dd>
          </div>
          <div>
            <dt className="text-slate-500">Năm xuất bản</dt>
            <dd>{data.PublishYear ?? "—"}</dd>
          </div>
          <div>
            <dt className="text-slate-500">Số trang</dt>
            <dd>{data.PageCount ?? "—"}</dd>
          </div>
          <div>
            <dt className="text-slate-500">Giá bìa</dt>
            <dd>{data.CoverPrice.toLocaleString("vi-VN")} đ</dd>
          </div>
          <div>
            <dt className="text-slate-500">Tình hình bản sao</dt>
            <dd>
              Còn {available} · Đang mượn {borrowed}
            </dd>
          </div>
        </dl>

        {data.Description && (
          <p className="mt-4 text-sm leading-relaxed text-slate-600">{data.Description}</p>
        )}

        <div className="mt-5">
          <AddToCartButton
            book={{ id: data.Id, code: data.Code, title: data.Title }}
            available={available}
          />
        </div>
      </section>

      {/* Danh sách bản sao vật lý */}
      <section className="rounded-2xl border border-slate-200 bg-white p-6">
        <h2 className="text-lg font-semibold text-slate-900">
          Bản sao trong thư viện ({data.Copies.length})
        </h2>

        {data.Copies.length === 0 ? (
          <p className="mt-3 text-sm text-slate-500">
            Đầu sách chưa có bản sao nào trên kệ.
          </p>
        ) : (
          <div className="mt-4 overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-slate-200 text-left text-slate-500">
                  <th className="py-2 pr-4">Mã vạch</th>
                  <th className="py-2 pr-4">Trạng thái</th>
                  <th className="py-2 pr-4">Tình trạng</th>
                  <th className="py-2">Kệ</th>
                </tr>
              </thead>
              <tbody>
                {data.Copies.map((copy) => (
                  <tr key={copy.Id} className="border-b border-slate-100">
                    <td className="py-2 pr-4 font-mono text-xs">{copy.Barcode}</td>
                    <td className="py-2 pr-4">
                      <StatusBadge value={copy.Status} />
                    </td>
                    <td className="py-2 pr-4 text-slate-600">
                      {CONDITION_LABELS[copy.Condition] ?? copy.Condition}
                    </td>
                    <td className="py-2 text-slate-600">{copy.ShelfCode ?? "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  )
}
