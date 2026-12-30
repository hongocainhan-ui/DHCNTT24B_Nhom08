import type { LoanItem, LoanStatus } from "@/api/circulation"
import { Badge } from "@/components/ui/badge"
import { LOAN_STATUS_STYLES, type LoanBadgeKey } from "@/lib/status-styles"

/** Còn bấy nhiêu ngày trở xuống thì báo "Sắp hết hạn" (cùng mốc với DueReminderJob). */
const DUE_SOON_DAYS = 2

/** Nhãn của một cuốn: Đang mượn / Sắp hết hạn / Quá hạn / Đã trả. */
export function LoanItemBadge({ item }: { item: LoanItem }) {
  const key: LoanBadgeKey = item.returnDate
    ? "returned"
    : item.overdueDays > 0
      ? "overdue"
      : (item.daysLeft ?? Infinity) <= DUE_SOON_DAYS
        ? "due_soon"
        : "borrowing"
  const style = LOAN_STATUS_STYLES[key]
  return <Badge className={style.className}>{style.label}</Badge>
}

const LOAN_STATUS: Record<LoanStatus, { label: string; className: string }> = {
  Reserved: { label: "Chờ nhận", className: "border-blue-200 bg-blue-50 text-blue-700" },
  Borrowing: LOAN_STATUS_STYLES.borrowing,
  Returned: LOAN_STATUS_STYLES.returned,
  Cancelled: { label: "Đã hủy", className: "border-slate-200 bg-slate-100 text-slate-600" },
  PickupExpired: { label: "Quá hạn lấy", className: "border-amber-200 bg-amber-50 text-amber-700" },
}

/** Nhãn của cả phiếu mượn. */
export function LoanStatusBadge({ status }: { status: LoanStatus }) {
  const style = LOAN_STATUS[status]
  return <Badge className={style.className}>{style.label}</Badge>
}
