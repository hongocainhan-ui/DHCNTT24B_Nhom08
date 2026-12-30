import { useState } from "react"
import { useQuery } from "@tanstack/react-query"
import { circulationApi } from "@/api/circulation"
import { DataState } from "@/components/shared/DataState"
import { LoanItemBadge, LoanStatusBadge } from "@/components/shared/LoanBadge"
import { Pagination } from "@/components/shared/Pagination"
import { formatDate, formatDateTime, formatMoney } from "@/lib/format"

export function LoanHistory() {
  const [page, setPage] = useState(1)
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ["me", "loans", page],
    queryFn: () => circulationApi.myLoans(page, 10),
    staleTime: 0,
  })

  return (
    <DataState
      isLoading={isLoading}
      error={error}
      isEmpty={data?.items.length === 0}
      emptyText="Bạn chưa có phiếu mượn nào."
      onRetry={refetch}
    >
      <div className="space-y-3">
        {data?.items.map((loan) => (
          <article key={loan.id} className="rounded-xl border border-slate-200 bg-white p-4">
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="font-semibold text-slate-900">{loan.code}</h2>
              <LoanStatusBadge status={loan.status} />
              <span className="text-xs text-slate-500">
                {loan.channel === "Online" ? "Đặt trực tuyến" : "Mượn tại quầy"} ·{" "}
                {formatDateTime(loan.createdAt)}
              </span>
            </div>
            <ul className="mt-2 divide-y divide-slate-100 text-sm">
              {loan.items.map((item) => (
                <li key={item.id} className="flex flex-wrap items-center justify-between gap-2 py-2">
                  <div>
                    <p className="font-medium">{item.title}</p>
                    {item.borrowDate && (
                      <p className="text-xs text-slate-500">
                        Mượn {formatDate(item.borrowDate)} · Hạn {formatDate(item.dueDate)}
                        {item.returnDate && ` · Trả ${formatDate(item.returnDate)}`}
                        {item.returnDate && item.overdueDays > 0 && ` · trễ ${item.overdueDays} ngày`}
                      </p>
                    )}
                  </div>
                  <div className="flex items-center gap-2">
                    {item.fineTotal > 0 && (
                      <span className="text-xs text-red-700">Phạt {formatMoney(item.fineTotal)}</span>
                    )}
                    {item.borrowDate && <LoanItemBadge item={item} />}
                  </div>
                </li>
              ))}
            </ul>
          </article>
        ))}
      </div>
      <Pagination page={page} totalPages={data?.totalPages ?? 1} onPageChange={setPage} />
    </DataState>
  )
}
