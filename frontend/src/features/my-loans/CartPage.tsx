import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { Trash2 } from "lucide-react"
import { Link, useNavigate } from "react-router-dom"
import { toast } from "sonner"
import { circulationApi } from "@/api/circulation"
import { HoldingMeter } from "@/components/shared/HoldingMeter"
import { Button, buttonVariants } from "@/components/ui/button"
import { errorText } from "@/lib/errors"
import { formatDate, formatDateTime } from "@/lib/format"
import { useCartStore } from "@/stores/cart"

/** "yyyy-MM-dd" theo giờ máy, cách hôm nay `days` ngày. */
function dateAfter(days: number) {
  const date = new Date()
  date.setDate(date.getDate() + days)
  const pad = (n: number) => String(n).padStart(2, "0")
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

/** Giỏ đặt mượn trực tuyến (UC6, BR-24): chọn ngày hẹn nhận trong 3 ngày tới rồi đặt. */
export default function CartPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { books, remove, clear } = useCartStore()
  const [pickupDays, setPickupDays] = useState(0)

  const { data: active } = useQuery({ queryKey: ["me", "active"], queryFn: circulationApi.myActiveItems })
  const reserve = useMutation({
    // Hẹn hôm nay thì gửi null để máy chủ tự lấy ngày của nó.
    mutationFn: () =>
      circulationApi.reserve(books.map((b) => b.id), pickupDays === 0 ? null : dateAfter(pickupDays)),
    onSuccess: (loan) => {
      toast.success(`Đã đặt phiếu ${loan.code}. Đến nhận trước ${formatDateTime(loan.pickupDeadline)}.`)
      clear()
      queryClient.invalidateQueries()
      navigate("/my/loans")
    },
  })

  const overLimit = active ? active.holding + books.length > active.max : false

  return (
    <div className="mx-auto max-w-3xl space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-xl font-bold text-slate-900">Giỏ đặt mượn</h1>
        {active && <HoldingMeter holding={active.holding} max={active.max} />}
      </div>

      {books.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500">
          <p>Giỏ đang trống.</p>
          <Link to="/books" className={buttonVariants({ className: "mt-4" })}>
            Tìm sách
          </Link>
        </div>
      ) : (
        <section className="rounded-xl border border-slate-200 bg-white p-5">
          <ul className="divide-y divide-slate-100">
            {books.map((book) => (
              <li key={book.id} className="flex items-center justify-between gap-3 py-2">
                <Link to={`/books/${book.id}`} className="min-w-0 hover:text-primary">
                  <p className="truncate text-sm font-medium">{book.title}</p>
                  <p className="text-xs text-slate-500">{book.code}</p>
                </Link>
                <Button
                  variant="ghost"
                  size="icon"
                  aria-label={`Bỏ ${book.title}`}
                  disabled={reserve.isPending}
                  onClick={() => {
                    remove(book.id)
                    reserve.reset()
                  }}
                >
                  <Trash2 />
                </Button>
              </li>
            ))}
          </ul>

          <label className="mt-4 flex flex-wrap items-center gap-3 text-sm text-slate-700">
            Ngày đến nhận
            <select
              className="h-9 rounded-md border border-slate-200 bg-white px-3"
              value={pickupDays}
              onChange={(event) => setPickupDays(Number(event.target.value))}
            >
              {[0, 1, 2, 3].map((days) => (
                <option key={days} value={days}>
                  {days === 0 ? "Hôm nay" : formatDate(dateAfter(days))}
                </option>
              ))}
            </select>
          </label>
          <p className="mt-2 text-xs text-slate-500">
            Sách được giữ đến hết ngày hẹn cộng 24 giờ. Bạn có thể tự hủy trong 3 giờ sau khi đặt.
          </p>

          {overLimit && active && (
            <p className="mt-3 text-sm text-amber-700">
              Bạn đang giữ {active.holding} cuốn, chỉ đặt thêm được {Math.max(0, active.max - active.holding)} cuốn (BR-21).
            </p>
          )}
          {reserve.error && (
            <p role="alert" className="mt-3 text-sm text-red-700">
              {errorText(reserve.error)}
            </p>
          )}

          <div className="mt-4 flex justify-end">
            <Button size="lg" disabled={overLimit || reserve.isPending} onClick={() => reserve.mutate()}>
              {reserve.isPending ? "Đang đặt…" : `Đặt mượn ${books.length} cuốn`}
            </Button>
          </div>
        </section>
      )}
    </div>
  )
}
