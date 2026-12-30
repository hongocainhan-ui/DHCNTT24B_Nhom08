import { useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import {
  circulationApi,
  type Fine,
  type LookupLoanItem,
  type ReturnCondition,
  type ReturnResult,
} from "@/api/circulation"
import { ScanInput } from "@/components/shared/ScanInput"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { PayFineButton } from "@/features/fines/PayFineButton"
import { errorText, toastError } from "@/lib/errors"
import { formatDate, formatMoney } from "@/lib/format"
import { fineReason, RETURN_CONDITIONS } from "@/lib/labels"

/** Quầy trả (UC7, R2 + R5): quét mã vạch → số ngày trễ + phạt dự kiến → xác nhận → thu phạt nếu có. */
export default function ReturnPage() {
  const queryClient = useQueryClient()
  const [returned, setReturned] = useState<ReturnResult[]>([])

  const lookup = useMutation({ mutationFn: circulationApi.lookup })
  const confirm = useMutation({
    mutationFn: ({ id, condition }: { id: string; condition: ReturnCondition }) =>
      circulationApi.returnItem(id, condition),
    onSuccess: (result) => {
      toast.success(`Đã nhận trả "${result.title}".`)
      setReturned((list) => [result, ...list])
      lookup.reset()
      queryClient.invalidateQueries()
    },
    onError: toastError,
  })

  function markPaid(paid: Fine) {
    setReturned((list) =>
      list.map((r) => ({ ...r, fines: r.fines.map((f) => (f.id === paid.id ? paid : f)) })),
    )
  }

  return (
    <div className="mx-auto max-w-4xl space-y-5">
      <div>
        <h1 className="text-xl font-bold text-slate-900">Quầy trả</h1>
        <p className="mt-1 text-sm text-slate-600">
          Quét mã vạch cuốn sách, không cần quét thẻ bạn đọc.
        </p>
      </div>

      <section className="rounded-xl border border-slate-200 bg-white p-5">
        <ScanInput
          label="Mã vạch sách trả"
          placeholder="Quét hoặc nhập mã vạch, vd. TL-000002-01"
          buttonLabel="Tra cứu"
          busy={lookup.isPending || confirm.isPending}
          onScan={(barcode) => lookup.mutate(barcode)}
        />
        {lookup.error && (
          <p role="alert" className="mt-3 text-sm text-red-700">
            {errorText(lookup.error)}
          </p>
        )}
      </section>

      {lookup.data && (
        <ReturnForm
          key={lookup.data.loanItemId}
          item={lookup.data}
          busy={confirm.isPending}
          onCancel={lookup.reset}
          onConfirm={(condition) => confirm.mutate({ id: lookup.data.loanItemId, condition })}
        />
      )}

      {returned.length > 0 && (
        <section className="rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="font-semibold text-slate-900">Vừa nhận trả ({returned.length})</h2>
          <ul className="mt-2 divide-y divide-slate-100">
            {returned.map((result) => (
              <ReturnedRow key={result.loanItemId} result={result} onPaid={markPaid} />
            ))}
          </ul>
        </section>
      )}
    </div>
  )
}

function ReturnForm({
  item,
  busy,
  onCancel,
  onConfirm,
}: {
  item: LookupLoanItem
  busy: boolean
  onCancel: () => void
  onConfirm: (condition: ReturnCondition) => void
}) {
  const [condition, setCondition] = useState<ReturnCondition>("Good")
  const isLate = item.overdueDays > 0

  return (
    <section className="rounded-xl border border-slate-200 bg-white p-5">
      <h2 className="text-lg font-semibold text-slate-900">{item.title}</h2>
      <p className="text-sm text-slate-500">
        <span className="font-mono">{item.barcode}</span> · Phiếu {item.loanCode}
      </p>

      <dl className="mt-4 grid gap-4 text-sm sm:grid-cols-3">
        <div>
          <dt className="text-slate-500">Người mượn</dt>
          <dd className="font-medium">
            {item.reader.name} ({item.reader.readerCode})
          </dd>
          {item.reader.phone && <dd className="text-slate-500">{item.reader.phone}</dd>}
        </div>
        <div>
          <dt className="text-slate-500">Ngày mượn</dt>
          <dd className="font-medium">{formatDate(item.borrowDate)}</dd>
        </div>
        <div>
          <dt className="text-slate-500">Hạn trả</dt>
          <dd className="font-medium">{formatDate(item.dueDate)}</dd>
        </div>
      </dl>

      <div
        className={`mt-4 flex flex-wrap items-center justify-between gap-2 rounded-lg border p-3 text-sm ${
          isLate
            ? "border-red-200 bg-red-50 text-red-700"
            : "border-emerald-200 bg-emerald-50 text-emerald-700"
        }`}
      >
        <span>{isLate ? `Trễ ${item.overdueDays} ngày` : "Đúng hạn"}</span>
        <span className="font-semibold">Phạt trễ dự kiến: {formatMoney(item.expectedLateFee)}</span>
      </div>

      <fieldset className="mt-4">
        <legend className="text-sm font-medium text-slate-900">Tình trạng sách khi nhận lại</legend>
        <div className="mt-2 flex flex-wrap gap-x-5 gap-y-2">
          {RETURN_CONDITIONS.map((option) => (
            <label key={option.value} className="flex items-center gap-2 text-sm text-slate-700">
              <input
                type="radio"
                name="condition"
                className="size-4"
                checked={condition === option.value}
                onChange={() => setCondition(option.value)}
              />
              {option.label}
            </label>
          ))}
        </div>
        {condition !== "Good" && (
          <p className="mt-2 text-sm text-amber-700">
            Tính thêm tiền bồi thường theo giá bìa {formatMoney(item.coverPrice)} khi xác nhận (BR-32).
          </p>
        )}
      </fieldset>

      <div className="mt-5 flex justify-end gap-2">
        <Button variant="outline" size="lg" disabled={busy} onClick={onCancel}>
          Bỏ qua
        </Button>
        <Button size="lg" disabled={busy} onClick={() => onConfirm(condition)}>
          {busy ? "Đang ghi nhận…" : "Xác nhận trả"}
        </Button>
      </div>
    </section>
  )
}

function ReturnedRow({ result, onPaid }: { result: ReturnResult; onPaid: (fine: Fine) => void }) {
  return (
    <li className="py-3 text-sm">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <span>
          <span className="font-medium">{result.title}</span>{" "}
          <span className="font-mono text-xs text-slate-500">{result.barcode}</span>
        </span>
        <span className="text-slate-500">
          {result.loanStatus === "Returned"
            ? `Phiếu ${result.loanCode} đã trả hết`
            : `Phiếu ${result.loanCode} còn sách chưa trả`}
        </span>
      </div>
      {result.fines.map((fine) => (
        <div key={fine.id} className="mt-2 flex flex-wrap items-center gap-3 rounded-lg bg-slate-50 px-3 py-2">
          <span>{fineReason(fine)}</span>
          <span className="font-semibold">{formatMoney(fine.amount)}</span>
          <span className="ml-auto">
            {fine.isPaid ? (
              <Badge className="border-emerald-200 bg-emerald-50 text-emerald-700">Đã thu</Badge>
            ) : (
              <PayFineButton fine={fine} onPaid={onPaid} />
            )}
          </span>
        </div>
      ))}
    </li>
  )
}
