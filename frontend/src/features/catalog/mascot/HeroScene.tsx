import { useEffect, useRef, useState } from "react"
import { LogoBooks } from "@/features/catalog/LogoBooks"
import { cn } from "@/lib/utils"

/**
 * Cảnh nền banner trang chủ, gồm các lớp chồng nhau: ảnh thư viện → linh vật 3D → logo trường → lời chào.
 * Logo nằm trên cùng nên che được linh vật khi nó núp phía sau.
 * Logo là nút mở bảng tất cả sách (LogoBooks); các lớp còn lại chỉ để trang trí.
 * three.js chỉ tải khi banner hiện ra; máy không có WebGL vẫn thấy ảnh và logo như thường.
 */
export function HeroScene() {
  const stage = useRef<HTMLDivElement>(null)
  const [greeting, setGreeting] = useState(false)

  useEffect(() => {
    const container = stage.current
    if (!container) return
    let cancelled = false
    let unmount: (() => void) | undefined
    const still = window.matchMedia("(prefers-reduced-motion: reduce)").matches

    import("./scene")
      .then(({ mountMascot }) => {
        if (!cancelled) unmount = mountMascot(container, { still, onGreeting: setGreeting })
      })
      .catch((error: unknown) => console.warn("Không hiển thị được linh vật 3D", error))

    return () => {
      cancelled = true
      unmount?.()
    }
  }, [])

  return (
    <div
      className="relative aspect-2/1 w-full overflow-hidden sm:aspect-9/4 lg:absolute lg:inset-0 lg:-z-10 lg:aspect-auto"
    >
      {/* Khung 16:9 đúng tỉ lệ ảnh để logo và linh vật luôn khớp vị trí; phần thừa trên dưới bị cắt. */}
      <div className="absolute inset-x-0 top-[40%] aspect-video -translate-y-[40%] lg:top-[71%] lg:-translate-y-[71%]">
        <img
          src="/backgrounds/thu-vien-hero-khong-logo.webp"
          alt=""
          className="absolute inset-0 size-full"
        />
        {/* Trùng STAGE_BOX trong scene.ts, tính theo % của 2560×1440. */}
        <div
          ref={stage}
          aria-hidden="true"
          className="absolute top-[13.889%] left-[39.0625%] h-[81.944%] w-[39.0625%]"
        />
        <LogoBooks className="absolute top-[28.75%] left-[38.906%] aspect-square w-[17.656%] bg-white p-[0.625%] shadow-lg shadow-black/25" />
        {/* Bong bóng lời chào, đuôi chỉ xuống đầu linh vật lúc nó đứng vẫy tay. */}
        <div
          aria-hidden="true"
          className={cn(
            "pointer-events-none absolute bottom-[52%] left-[59%] w-[34%] origin-bottom-left rounded-lg bg-white px-1.5 py-1 text-center text-[10px] leading-tight font-semibold text-balance text-[#005a9c] shadow-lg shadow-black/30 transition duration-300 sm:w-max sm:rounded-xl sm:px-3 sm:py-1.5 sm:text-xs lg:text-sm",
            greeting ? "scale-100 opacity-100" : "scale-75 opacity-0",
          )}
        >
          <span className="sm:block">Chào bạn đến với thư viện</span>{" "}
          <span className="sm:block">Trường Đại học Đồng Tháp!</span>
          <span className="absolute top-full left-[12%] border-x-6 border-t-8 border-x-transparent border-t-white sm:border-x-7 sm:border-t-10" />
        </div>
      </div>
    </div>
  )
}
