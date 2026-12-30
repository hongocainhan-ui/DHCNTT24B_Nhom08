import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { circulationApi } from "@/api/circulation"
import { DataState } from "@/components/shared/DataState"
import { LoanStatusBadge } from "@/components/shared/LoanBadge"
import { Button } from "@/components/ui/button"
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog"
import { toastError } from "@/lib/errors"
import { formatDateTime } from "@/lib/format"

/** Phiếu đặt trước đang chờ nhận, kèm nút Hủy đặt (BR-24). Quá hạn hủy thì backend từ chối. */
export function ReservedLoanCard({ loanId }: { loanId: string }) {
  const queryClient = useQueryClient()
  const [confirming, setConfirming] = useState(false)
  const { data: loan, isLoading, error, refetch } = useQuery({
    queryKey: ["me", "loan", loanId],
    queryFn: () => circulationApi.loan(loanId),
  })
  const cancel = useMutation({
    mutationFn: () => circulationApi.cancelLoan(loanId),
    onSuccess: (result) => {
      toast.success(`Đã hủy phiếu ${result.code}.`)
      queryClient.invalidateQueries()
    },
    onError: toastError,
    onSettled: () => setConfirming(false),
  })

  return (
    <DataState isLoading={isLoading} error={error} isEmpty={false} emptyText="" onRetry={refetch}>
      {loan && (
        <article className="flex flex-wrap items-start justify-between gap-4 rounded-xl border border-blue-200 bg-white p-4">
          <div className="space-y-1">
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="font-semibold text-slate-900">Phiếu đặt {loan.code}</h2>
              <LoanStatusBadge status={loan.status} />
            </div>
            <ul className="text-sm text-slate-700">
              {loan.items.map((item) => (
                <li key={item.id}>{item.title}</li>
              ))}
            </ul>
            <p className="text-sm">
              Mang thẻ đến quầy nhận trước{" "}
              <span className="font-medium">{formatDateTime(loan.pickupDeadline)}</span>
            </p>
            <p className="text-xs text-slate-500">
              Tự hủy được đến {formatDateTime(loan.cancelDeadline)}
            </p>
          </div>
          <Button variant="destructive" onClick={() => setConfirming(true)}>
            Hủy đặt
          </Button>

          <Dialog open={confirming} onOpenChange={setConfirming}>
            <DialogContent showCloseButton={false}>
              <DialogHeader>
                <DialogTitle>Hủy phiếu đặt {loan.code}?</DialogTitle>
                <DialogDescription>Sách đang giữ cho bạn sẽ được trả về kệ.</DialogDescription>
              </DialogHeader>
              <DialogFooter>
                <Button variant="outline" onClick={() => setConfirming(false)}>
                  Giữ phiếu
                </Button>
                <Button variant="destructive" disabled={cancel.isPending} onClick={() => cancel.mutate()}>
                  Hủy đặt
                </Button>
              </DialogFooter>
            </DialogContent>
          </Dialog>
        </article>
      )}
    </DataState>
  )
}
