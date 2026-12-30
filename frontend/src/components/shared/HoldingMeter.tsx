/**
 * Thước "Đang giữ x/5 cuốn" (BR-21: mỗi bạn đọc tối đa 5 cuốn).
 * Dựng sẵn để dùng ở quầy mượn và trang bạn đọc; khi API cấu hình
 * MaxBooksPerReader trả giá trị khác, truyền vào prop max.
 */
export function HoldingMeter({ holding, max = 5 }: { holding: number; max?: number }) {
  return (
    <div className="flex items-center gap-2">
      <div className="flex gap-1">
        {Array.from({ length: max }, (_, index) => (
          <span
            key={index}
            className={`size-2.5 rounded-full ${
              index < holding ? "bg-primary" : "bg-white ring-1 ring-slate-400"
            }`}
          />
        ))}
      </div>
      <span className="text-xs font-medium text-slate-800">
        Đang giữ {holding}/{max}
      </span>
    </div>
  )
}
