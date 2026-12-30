/** 3000 → "3.000 đ" */
export function formatMoney(amount: number) {
  return `${amount.toLocaleString("vi-VN")} đ`
}

/** Ngày dạng "2026-12-28" (DateOnly của backend) → "28/12/2026", không qua múi giờ. */
export function formatDate(date?: string | null) {
  if (!date) return "—"
  const [year, month, day] = date.slice(0, 10).split("-")
  return `${day}/${month}/${year}`
}

/** Thời điểm UTC → giờ máy, vd. "14:30 28/12/2026". */
export function formatDateTime(value?: string | null) {
  if (!value) return "—"
  return new Date(value).toLocaleString("vi-VN", {
    hour: "2-digit",
    minute: "2-digit",
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
  })
}
