import type { ReactNode } from "react"
import { Button } from "@/components/ui/button"

/** Khung đang tải / lỗi / rỗng dùng cho các danh sách mượn, trả, phạt. */
export function DataState({
  isLoading,
  error,
  isEmpty,
  emptyText,
  onRetry,
  children,
}: {
  isLoading: boolean
  error: Error | null
  isEmpty: boolean
  emptyText: string
  onRetry: () => void
  children: ReactNode
}) {
  if (isLoading) {
    return (
      <div className="space-y-2" aria-busy="true" aria-label="Đang tải">
        {Array.from({ length: 4 }, (_, i) => (
          <div key={i} className="h-14 animate-pulse rounded-lg border border-slate-200 bg-slate-100" />
        ))}
      </div>
    )
  }

  if (error) {
    return (
      <div
        role="alert"
        className="flex flex-wrap items-center gap-3 rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700"
      >
        Không tải được dữ liệu: {error.message}
        <Button variant="outline" size="sm" onClick={onRetry}>
          Thử lại
        </Button>
      </div>
    )
  }

  if (isEmpty) {
    return (
      <div className="rounded-xl border border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500">
        {emptyText}
      </div>
    )
  }

  return children
}
