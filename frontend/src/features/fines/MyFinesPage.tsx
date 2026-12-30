import { useQuery } from "@tanstack/react-query"
import { circulationApi } from "@/api/circulation"
import { DataState } from "@/components/shared/DataState"
import { Badge } from "@/components/ui/badge"
import { formatDateTime, formatMoney } from "@/lib/format"
import { fineReason } from "@/lib/labels"

/** Tiền phạt của tôi: khoản chưa nộp xếp trước, nộp tiền mặt tại quầy (BR-34). */
export default function MyFinesPage() {
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ["me", "fines"],
    queryFn: circulationApi.myFines,
    staleTime: 0,
  })

  return (
    <div className="space-y-5">
      <h1 className="text-xl font-bold text-slate-900">Tiền phạt</h1>
      <DataState
        isLoading={isLoading}
        error={error}
        isEmpty={data?.items.length === 0}
        emptyText="Bạn không có khoản phạt nào."
        onRetry={refetch}
      >
        {data && data.unpaidTotal > 0 && (
          <div className="mb-3 rounded-xl border border-red-200 bg-red-50 p-4 text-red-700">
            <p className="text-sm">Chưa nộp</p>
            <p className="text-2xl font-bold">{formatMoney(data.unpaidTotal)}</p>
            <p className="mt-1 text-sm">Nộp tiền mặt tại quầy thư viện để mượn sách trở lại.</p>
          </div>
        )}
        <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
          {data?.items.map((fine) => (
            <li key={fine.id} className="flex flex-wrap items-center justify-between gap-3 p-4 text-sm">
              <div>
                <p className="font-medium text-slate-900">{fine.title}</p>
                <p className="text-xs text-slate-500">
                  {fineReason(fine)} · Phiếu {fine.loanCode} · {formatDateTime(fine.createdAt)}
                </p>
              </div>
              <div className="flex items-center gap-3">
                <span className="font-semibold">{formatMoney(fine.amount)}</span>
                {fine.isPaid ? (
                  <Badge className="border-emerald-200 bg-emerald-50 text-emerald-700">Đã nộp</Badge>
                ) : (
                  <Badge className="border-red-200 bg-red-50 text-red-700">Chưa nộp</Badge>
                )}
              </div>
            </li>
          ))}
        </ul>
      </DataState>
    </div>
  )
}
