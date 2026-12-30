import { useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { CircleCheck, Trash2 } from "lucide-react"
import { toast } from "sonner"
import { circulationApi } from "@/api/circulation"
import { ScanInput } from "@/components/shared/ScanInput"
import { Button } from "@/components/ui/button"
import { errorText, toastError } from "@/lib/errors"
import { formatDate } from "@/lib/format"
import { findCopy, type ScannedCopy } from "./findCopy"
import { ReaderPanel } from "./ReaderPanel"
import { ReservedLoans } from "./ReservedLoans"

interface Receipt {
  code: string
  readerName: string
  items: { barcode: string; title: string; dueDate?: string | null }[]
}

/** Quầy mượn (UC5, R1 + R4): quét QR thẻ → "đang giữ x/5" → quét mã vạch từng cuốn → xác nhận. */
export default function CheckoutPage() {
  const queryClient = useQueryClient()
  const [qrToken, setQrToken] = useState("")
  const [copies, setCopies] = useState<ScannedCopy[]>([])
  const [scanError, setScanError] = useState<string | null>(null)
  const [receipt, setReceipt] = useState<Receipt | null>(null)

  const scanCard = useMutation({
    mutationFn: (token: string) => circulationApi.scanCard(token),
    onMutate: () => setReceipt(null),
    onSuccess: (_, token) => setQrToken(token),
  })
  const reader = scanCard.data

  const addCopy = useMutation({
    mutationFn: findCopy,
    onMutate: () => setScanError(null),
    onSuccess: (copy) => {
      if (copies.some((c) => c.barcode === copy.barcode)) {
        setScanError(`Mã vạch ${copy.barcode} đã có trong danh sách.`)
      } else if (copies.some((c) => c.bookId === copy.bookId)) {
        setScanError(`Đã chọn một bản khác của "${copy.title}" (BR-22).`)
      } else {
        setCopies([...copies, copy])
      }
    },
    onError: (error) => setScanError(errorText(error)),
  })

  const checkout = useMutation({
    mutationFn: () => circulationApi.checkout(qrToken, copies.map((c) => c.barcode)),
    onSuccess: (result) => {
      toast.success(`Đã lập phiếu mượn ${result.loanCode}.`)
      queryClient.invalidateQueries()
      finish({ code: result.loanCode, readerName: result.reader.name, items: result.items })
    },
    onError: toastError,
  })

  function reset() {
    scanCard.reset()
    setQrToken("")
    setCopies([])
    setScanError(null)
  }

  function finish(done: Receipt) {
    reset()
    setReceipt(done)
  }

  const isFull = reader ? reader.holding + copies.length >= reader.max : false

  return (
    <div className="mx-auto max-w-4xl space-y-5">
      <div>
        <h1 className="text-xl font-bold text-slate-900">Quầy mượn</h1>
        <p className="mt-1 text-sm text-slate-600">
          Quét thẻ bạn đọc, quét mã vạch từng cuốn rồi xác nhận.
        </p>
      </div>

      {receipt && <ReceiptPanel receipt={receipt} />}

      {!reader && (
        <section className="rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="mb-3 font-semibold text-slate-900">1. Quét mã QR thẻ bạn đọc</h2>
          <ScanInput
            label="Mã QR thẻ bạn đọc"
            placeholder="Quét hoặc dán mã QR thẻ…"
            busy={scanCard.isPending}
            onScan={(token) => scanCard.mutate(token)}
          />
          {scanCard.error && (
            <p role="alert" className="mt-3 text-sm text-red-700">
              {errorText(scanCard.error)}
            </p>
          )}
        </section>
      )}

      {reader && (
        <>
          <ReaderPanel reader={reader} selectedCount={copies.length} onReset={reset} />
          <ReservedLoans
            readerCode={reader.readerCode}
            qrToken={qrToken}
            onHandedOver={(loan) =>
              finish({ code: loan.code, readerName: loan.reader.name, items: loan.items })
            }
          />
        </>
      )}

      {reader?.canBorrow && (
        <section className="rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="mb-3 font-semibold text-slate-900">2. Quét mã vạch sách</h2>
          <ScanInput
            label="Mã vạch sách"
            placeholder="Vd. TL-000002-01"
            buttonLabel="Thêm"
            busy={addCopy.isPending}
            disabled={isFull || checkout.isPending}
            onScan={(barcode) => addCopy.mutate(barcode)}
          />
          {isFull && (
            <p className="mt-3 text-sm text-amber-700">
              Đã đủ {reader.max} cuốn, không thêm được nữa (BR-21).
            </p>
          )}
          {scanError && (
            <p role="alert" className="mt-3 text-sm text-red-700">
              {scanError}
            </p>
          )}

          {copies.length > 0 && (
            <ul className="mt-4 divide-y divide-slate-100 rounded-lg border border-slate-200">
              {copies.map((copy) => (
                <li key={copy.barcode} className="flex items-center justify-between gap-3 px-3 py-2">
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium text-slate-900">{copy.title}</p>
                    <p className="font-mono text-xs text-slate-500">{copy.barcode}</p>
                  </div>
                  <Button
                    variant="ghost"
                    size="icon"
                    aria-label={`Bỏ ${copy.title}`}
                    disabled={checkout.isPending}
                    onClick={() => setCopies(copies.filter((c) => c.barcode !== copy.barcode))}
                  >
                    <Trash2 />
                  </Button>
                </li>
              ))}
            </ul>
          )}

          <div className="mt-4 flex justify-end">
            <Button
              size="lg"
              disabled={copies.length === 0 || addCopy.isPending || checkout.isPending}
              onClick={() => checkout.mutate()}
            >
              {checkout.isPending ? "Đang lập phiếu…" : `Xác nhận mượn ${copies.length} cuốn`}
            </Button>
          </div>
        </section>
      )}
    </div>
  )
}

function ReceiptPanel({ receipt }: { receipt: Receipt }) {
  return (
    <section role="status" className="rounded-xl border border-emerald-200 bg-emerald-50 p-5">
      <h2 className="flex items-center gap-2 font-semibold text-emerald-800">
        <CircleCheck className="size-5" /> Phiếu {receipt.code} · {receipt.readerName}
      </h2>
      <ul className="mt-3 space-y-1 text-sm text-slate-700">
        {receipt.items.map((item) => (
          <li key={item.barcode} className="flex flex-wrap justify-between gap-x-4">
            <span>
              {item.title} <span className="font-mono text-xs text-slate-500">{item.barcode}</span>
            </span>
            <span className="font-medium">Hạn trả {formatDate(item.dueDate)}</span>
          </li>
        ))}
      </ul>
    </section>
  )
}
