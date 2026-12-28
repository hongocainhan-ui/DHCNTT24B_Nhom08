import { Badge } from "@/components/ui/badge"
import { COPY_STATUS_STYLES, type CopyStatusKey } from "@/lib/status-styles"

/**
 * Nhãn trạng thái dùng chung cho bản sao sách
 * (Available / OnHold / Borrowed / Withdrawn).
 * Trạng thái thẻ QR và phiếu mượn dùng bảng màu riêng trong lib/status-styles.ts.
 */
export function StatusBadge({
  value,
  className,
}: {
  value: CopyStatusKey | string
  className?: string
}) {
  const style =
    COPY_STATUS_STYLES[value as CopyStatusKey] ?? {
      label: value,
      className: "border-slate-200 bg-slate-100 text-slate-600",
    }

  return (
    <Badge className={style.className + (className ? ` ${className}` : "")}>
      {style.label}
    </Badge>
  )
}
