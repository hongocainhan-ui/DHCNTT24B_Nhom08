import { useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { circulationApi, type Fine } from "@/api/circulation"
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
import { formatMoney } from "@/lib/format"
import { fineReason } from "@/lib/labels"

/** Nút "Đã thu" (BR-34), hỏi lại trước vì không hoàn tác được. Dùng ở màn Thu phạt và Quầy trả. */
export function PayFineButton({ fine, onPaid }: { fine: Fine; onPaid?: (fine: Fine) => void }) {
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const pay = useMutation({
    mutationFn: () => circulationApi.payFine(fine.id),
    onSuccess: (paid) => {
      toast.success(`Đã thu ${formatMoney(paid.amount)} của ${paid.reader.name}.`)
      setOpen(false)
      queryClient.invalidateQueries()
      onPaid?.(paid)
    },
    onError: toastError,
  })

  return (
    <>
      <Button size="sm" onClick={() => setOpen(true)}>
        Đã thu
      </Button>
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent showCloseButton={false}>
          <DialogHeader>
            <DialogTitle>Xác nhận đã thu {formatMoney(fine.amount)}?</DialogTitle>
            <DialogDescription>
              {fine.reader.name} ({fine.reader.readerCode}) · {fineReason(fine)} · {fine.title}
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpen(false)}>
              Quay lại
            </Button>
            <Button disabled={pay.isPending} onClick={() => pay.mutate()}>
              Đã nhận tiền
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  )
}
