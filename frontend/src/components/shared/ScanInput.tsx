import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react"
import { ScanLine } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"

/**
 * Ô quét mã ở quầy: máy quét cầm tay (gõ mã rồi Enter) hoặc nhập / dán tay.
 * Khi có QrScanner dùng webcam (Kim Ngân), truyền vào `camera` và cho nó gọi cùng hàm onScan của trang.
 */
export function ScanInput({
  label,
  placeholder,
  buttonLabel = "Nhập",
  busy = false,
  disabled = false,
  onScan,
  camera,
}: {
  label: string
  placeholder?: string
  buttonLabel?: string
  busy?: boolean
  disabled?: boolean
  onScan: (code: string) => void
  camera?: ReactNode
}) {
  const [value, setValue] = useState("")
  const inputRef = useRef<HTMLInputElement>(null)

  // Trả con trỏ về ô quét sau mỗi lần xử lý, để quét liên tục không cần chuột.
  useEffect(() => {
    if (!busy && !disabled) inputRef.current?.focus()
  }, [busy, disabled])

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const code = value.trim()
    if (!code || busy || disabled) return
    setValue("")
    onScan(code)
  }

  return (
    <div className="space-y-3">
      <form onSubmit={handleSubmit} className="flex gap-2">
        <div className="relative min-w-0 flex-1">
          <ScanLine className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-slate-400" />
          <Input
            ref={inputRef}
            aria-label={label}
            placeholder={placeholder ?? label}
            className="h-10 pl-9"
            autoComplete="off"
            spellCheck={false}
            value={value}
            disabled={disabled}
            readOnly={busy}
            onChange={(event) => setValue(event.target.value)}
          />
        </div>
        <Button type="submit" className="h-10 px-4" disabled={busy || disabled || !value.trim()}>
          {busy ? "Đang xử lý…" : buttonLabel}
        </Button>
      </form>
      {camera}
    </div>
  )
}
