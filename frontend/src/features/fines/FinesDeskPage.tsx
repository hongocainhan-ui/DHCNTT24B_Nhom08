import { useState, type FormEvent } from "react"
import { Tabs } from "@/components/shared/Tabs"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { FinesTable } from "./FinesTable"
import { OverdueTable } from "./OverdueTable"

const TABS = [
  { value: "unpaid", label: "Chưa thu" },
  { value: "paid", label: "Đã thu" },
  { value: "overdue", label: "Phiếu quá hạn" },
] as const

type Tab = (typeof TABS)[number]["value"]

/** Thu phạt (UC8, R5) và danh sách phiếu quá hạn. */
export default function FinesDeskPage() {
  const [tab, setTab] = useState<Tab>("unpaid")
  const [draft, setDraft] = useState("")
  const [q, setQ] = useState("")

  function handleSearch(event: FormEvent) {
    event.preventDefault()
    setQ(draft.trim())
  }

  // key: đổi tab hoặc từ khóa thì bảng quay về trang 1.
  const key = `${tab}|${q}`

  return (
    <div className="space-y-5">
      <div>
        <h1 className="text-xl font-bold text-slate-900">Thu phạt</h1>
        <p className="mt-1 text-sm text-slate-600">
          Bạn đọc còn khoản chưa nộp thì chưa mượn thêm được.
        </p>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <Tabs label="Loại danh sách" value={tab} options={[...TABS]} onChange={setTab} />
        <form onSubmit={handleSearch} className="flex w-full gap-2 sm:w-96">
          <Input
            aria-label="Tìm kiếm"
            placeholder={tab === "overdue" ? "Tên, mã bạn đọc, số phiếu…" : "Tên, mã bạn đọc, số phiếu, mã vạch…"}
            value={draft}
            onChange={(event) => setDraft(event.target.value)}
          />
          <Button type="submit" variant="outline">
            Tìm
          </Button>
        </form>
      </div>

      {tab === "overdue" ? (
        <OverdueTable key={key} q={q} />
      ) : (
        <FinesTable key={key} isPaid={tab === "paid"} q={q} />
      )}
    </div>
  )
}
