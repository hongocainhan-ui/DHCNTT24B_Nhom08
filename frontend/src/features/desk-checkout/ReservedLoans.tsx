import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { circulationApi, type LoanDetail } from "@/api/circulation"
import { Button } from "@/components/ui/button"
import { toastError } from "@/lib/errors"
import { formatDateTime } from "@/lib/format"

/** Phiếu đặt trước của bạn đọc vừa quét thẻ (BR-26). Không có phiếu nào thì không hiện gì. */
export function ReservedLoans({
  readerCode,
  qrToken,
  onHandedOver,
}: {
  readerCode: string
  qrToken: string
  onHandedOver: (loan: LoanDetail) => void
}) {
  const queryClient = useQueryClient()
  const { data } = useQuery({
    queryKey: ["loans", "reserved", readerCode],
    queryFn: () => circulationApi.loans({ status: "Reserved", q: readerCode, pageSize: 100 }),
    staleTime: 0,
  })
  const handover = useMutation({
    mutationFn: (loanId: string) => circulationApi.handover(loanId, qrToken),
    onSuccess: (loan) => {
      toast.success(`Đã giao sách của phiếu ${loan.code}.`)
      queryClient.invalidateQueries()
      onHandedOver(loan)
    },
    onError: toastError,
  })

  const loans = data?.items.filter((loan) => loan.reader.readerCode === readerCode) ?? []
  if (loans.length === 0) return null

  return (
    <section className="rounded-xl border border-blue-200 bg-blue-50 p-5">
      <h2 className="font-semibold text-slate-900">Sách đặt trước chờ nhận</h2>
      <ul className="mt-3 space-y-2">
        {loans.map((loan) => (
          <li
            key={loan.id}
            className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-blue-200 bg-white p-3 text-sm"
          >
            <span>
              <span className="font-medium">{loan.code}</span> · {loan.itemCount} cuốn · giữ đến{" "}
              {formatDateTime(loan.pickupDeadline)}
            </span>
            <Button size="sm" disabled={handover.isPending} onClick={() => handover.mutate(loan.id)}>
              Giao sách
            </Button>
          </li>
        ))}
      </ul>
    </section>
  )
}
