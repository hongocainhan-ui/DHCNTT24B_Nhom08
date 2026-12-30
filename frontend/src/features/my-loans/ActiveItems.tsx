import { useMutation, useQueryClient, type UseQueryResult } from "@tanstack/react-query"
import { toast } from "sonner"
import { circulationApi, type MyActiveItems } from "@/api/circulation"
import { DataState } from "@/components/shared/DataState"
import { LoanItemBadge } from "@/components/shared/LoanBadge"
import { Button } from "@/components/ui/button"
import { toastError } from "@/lib/errors"
import { formatDate, formatMoney } from "@/lib/format"
import { ReservedLoanCard } from "./ReservedLoanCard"

export function ActiveItems({ query }: { query: UseQueryResult<MyActiveItems> }) {
  const queryClient = useQueryClient()
  const renew = useMutation({
    mutationFn: circulationApi.renew,
    onSuccess: (item) => {
      toast.success(`Đã gia hạn "${item.title}" đến ${formatDate(item.dueDate)}.`)
      queryClient.invalidateQueries({ queryKey: ["me"] })
    },
    onError: toastError,
  })

  const items = query.data?.items ?? []
  const borrowing = items.filter((x) => x.loanStatus === "Borrowing")
  const reservedLoanIds = [
    ...new Set(items.filter((x) => x.loanStatus === "Reserved").map((x) => x.item.loanId)),
  ]

  return (
    <DataState
      isLoading={query.isLoading}
      error={query.error}
      isEmpty={items.length === 0}
      emptyText="Bạn chưa mượn cuốn nào."
      onRetry={query.refetch}
    >
      <div className="space-y-3">
        {reservedLoanIds.map((id) => (
          <ReservedLoanCard key={id} loanId={id} />
        ))}

        {borrowing.map(({ item, canRenew, renewBlockedReason }) => (
          <article
            key={item.id}
            className="flex flex-wrap items-center justify-between gap-4 rounded-xl border border-slate-200 bg-white p-4"
          >
            <div className="min-w-0 space-y-1">
              <div className="flex flex-wrap items-center gap-2">
                <h2 className="font-semibold text-slate-900">{item.title}</h2>
                <LoanItemBadge item={item} />
              </div>
              <p className="text-xs text-slate-500">
                {item.barcode} · Phiếu {item.loanCode} · Mượn {formatDate(item.borrowDate)}
                {item.renewalCount > 0 && ` · Đã gia hạn ${item.renewalCount} lần`}
              </p>
              <p className="text-sm">
                Hạn trả <span className="font-medium">{formatDate(item.dueDate)}</span>
                {item.overdueDays > 0 ? (
                  <span className="text-red-700">
                    {" "}
                    · trễ {item.overdueDays} ngày, phạt dự kiến {formatMoney(item.expectedLateFee)}
                  </span>
                ) : (
                  <span className="text-slate-500">
                    {" "}
                    · {item.daysLeft === 0 ? "hôm nay là hạn cuối" : `còn ${item.daysLeft} ngày`}
                  </span>
                )}
              </p>
            </div>
            <div className="sm:text-right">
              <Button
                variant="outline"
                disabled={!canRenew || renew.isPending}
                onClick={() => renew.mutate(item.id)}
              >
                Gia hạn
              </Button>
              {renewBlockedReason && (
                <p className="mt-1 text-xs text-slate-500">{renewBlockedReason}</p>
              )}
            </div>
          </article>
        ))}
      </div>
    </DataState>
  )
}
