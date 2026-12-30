import type { Fine, ReturnCondition } from "@/api/circulation"

export const RETURN_CONDITIONS: { value: ReturnCondition; label: string }[] = [
  { value: "Good", label: "Tốt, nguyên vẹn" },
  { value: "MinorDamage", label: "Hư nhẹ" },
  { value: "HeavyDamage", label: "Hư nặng" },
  { value: "Lost", label: "Mất sách" },
]

/** "Trễ 3 ngày" / "Hư hỏng" / "Mất sách" */
export function fineReason(fine: Fine) {
  if (fine.type === "Late") return `Trễ ${fine.overdueDays} ngày`
  return fine.type === "Damage" ? "Hư hỏng" : "Mất sách"
}
