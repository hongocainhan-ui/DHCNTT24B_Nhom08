import { useState } from "react"
import { useQuery } from "@tanstack/react-query"
import { Link } from "react-router-dom"
import { circulationApi } from "@/api/circulation"
import { HoldingMeter } from "@/components/shared/HoldingMeter"
import { Tabs } from "@/components/shared/Tabs"
import { formatMoney } from "@/lib/format"
import { ActiveItems } from "./ActiveItems"
import { LoanHistory } from "./LoanHistory"

const TABS = [
  { value: "active", label: "Đang mượn" },
  { value: "history", label: "Lịch sử" },
] as const

/** Sách đang mượn và lịch sử phiếu mượn của bạn đọc (UC9). */
export default function MyLoansPage() {
  const [tab, setTab] = useState<"active" | "history">("active")
  const active = useQuery({
    queryKey: ["me", "active"],
    queryFn: circulationApi.myActiveItems,
    staleTime: 0,
  })

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-xl font-bold text-slate-900">Sách đang mượn</h1>
        {active.data && <HoldingMeter holding={active.data.holding} max={active.data.max} />}
      </div>

      {active.data && active.data.unpaidFineTotal > 0 && (
        <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">
          <span>
            Bạn còn {formatMoney(active.data.unpaidFineTotal)} tiền phạt chưa nộp nên chưa mượn thêm hay
            gia hạn được.
          </span>
          <Link to="/my/fines" className="font-medium underline">
            Xem tiền phạt
          </Link>
        </div>
      )}

      <Tabs label="Xem" value={tab} options={[...TABS]} onChange={setTab} />
      {tab === "active" ? <ActiveItems query={active} /> : <LoanHistory />}
    </div>
  )
}
