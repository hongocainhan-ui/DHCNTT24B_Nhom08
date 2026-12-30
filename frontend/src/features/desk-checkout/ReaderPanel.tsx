import { CircleAlert, CircleCheck } from "lucide-react"
import type { ReaderBorrowStatus } from "@/api/circulation"
import { HoldingMeter } from "@/components/shared/HoldingMeter"
import { Button } from "@/components/ui/button"
import { formatDate, formatMoney } from "@/lib/format"

/** Thông tin bạn đọc sau khi quét thẻ: đang giữ x/5, hạn thẻ và được mượn hay không (kèm lý do). */
export function ReaderPanel({
  reader,
  selectedCount,
  onReset,
}: {
  reader: ReaderBorrowStatus
  selectedCount: number
  onReset: () => void
}) {
  return (
    <section className="rounded-xl border border-slate-200 bg-white p-5">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 className="text-lg font-semibold text-slate-900">{reader.name}</h2>
          <p className="text-sm text-slate-500">
            {reader.readerCode} · Thẻ {reader.cardNo} · Hạn thẻ {formatDate(reader.cardExpiresAt)}
          </p>
        </div>
        <Button variant="outline" size="sm" onClick={onReset}>
          Đổi bạn đọc
        </Button>
      </div>

      <div className="mt-4 flex flex-wrap items-center gap-x-6 gap-y-2">
        <HoldingMeter holding={reader.holding} max={reader.max} />
        {selectedCount > 0 && (
          <span className="text-xs font-medium text-primary">+ {selectedCount} cuốn đang chọn</span>
        )}
        {reader.unpaidFineTotal > 0 && (
          <span className="text-xs font-medium text-red-700">
            Nợ phạt {formatMoney(reader.unpaidFineTotal)}
          </span>
        )}
      </div>

      {reader.canBorrow ? (
        <p className="mt-4 flex items-center gap-2 text-sm text-emerald-700">
          <CircleCheck className="size-4 shrink-0" /> Đủ điều kiện mượn sách
        </p>
      ) : (
        <p
          role="alert"
          className="mt-4 flex items-start gap-2 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
        >
          <CircleAlert className="mt-0.5 size-4 shrink-0" />
          <span>
            Không mượn được: {reader.denyReason}
            {reader.denyCode?.startsWith("BR-") && ` (${reader.denyCode})`}
          </span>
        </p>
      )}
    </section>
  )
}
