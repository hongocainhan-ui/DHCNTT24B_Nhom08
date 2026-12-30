import { useRef, useState, type CSSProperties } from "react"
import { useQuery } from "@tanstack/react-query"
import { XIcon } from "lucide-react"
import { bookApi, type BookListItemDto } from "@/api/books"
import { BookCard } from "@/components/shared/BookCard"
import { Button } from "@/components/ui/button"
import { Dialog, DialogClose, DialogPortal, DialogTitle } from "@/components/ui/dialog"
import { Dialog as DialogPrimitive } from "@base-ui/react/dialog"
import { cn } from "@/lib/utils"

/** Backend giới hạn 100 đầu sách mỗi trang, nên lấy trang đầu rồi tải song song các trang còn lại. */
async function loadAllBooks(): Promise<BookListItemDto[]> {
  const load = (page: number) => bookApi.list({ sort: "title", page, pageSize: 100 })
  const first = await load(1)
  const rest = await Promise.all(
    Array.from({ length: Math.max(0, first.TotalPages - 1) }, (_, i) => load(i + 2)),
  )
  return [first, ...rest].flatMap((r) => r.Items)
}

interface Origin {
  x: number
  y: number
  size: number
}

/**
 * Mép màn hình lượn sóng nối tiếp dải trắng trong ảnh banner, đi qua tâm logo (x là --edge, xem index.css).
 * Trả về clip-path cho phần nội dung bên trái mép và cho dải trắng nằm trên mép.
 */
function waveClips({ y, size }: Origin) {
  const height = window.innerHeight
  const band = size * 0.1
  const at = (py: number) => -size * (0.1 + 0.22 * Math.sin((Math.PI * (py - y)) / (2 * size)))
  const point = (dx: number, py: string) => `calc(var(--edge) + ${dx.toFixed(1)}px) ${py}`
  const samples = Array.from({ length: 61 }, (_, i) => {
    const py = (height * i) / 60
    return { dx: at(py), py: i === 60 ? "100%" : `${py.toFixed(1)}px` }
  })
  const line = samples.map((s) => point(s.dx, s.py))
  const back = samples.map((s) => point(s.dx + band, s.py)).reverse()
  return {
    sheet: `polygon(0 0, ${line.join(", ")}, 0 100%)`,
    band: `polygon(${[...line, ...back].join(", ")})`,
  }
}

/**
 * Logo trường trên banner: bấm vào thì dải sóng trắng được vén sang phải, kéo logo đi theo và lộ ra
 * bảng tất cả sách; đóng thì logo kéo màn trở lại. Hiệu ứng nằm ở `.book-curtain` trong index.css.
 */
export function LogoBooks({ className }: { className?: string }) {
  const logo = useRef<HTMLButtonElement>(null)
  const [open, setOpen] = useState(false)
  const [origin, setOrigin] = useState<Origin>({ x: 0, y: 0, size: 0 })
  // Logo thật ẩn đi trong lúc bản sao của nó đang bị kéo theo màn.
  const [dragging, setDragging] = useState(false)
  const clips = waveClips(origin)

  const { data, isPending, isError, refetch } = useQuery({
    queryKey: ["all-books"],
    queryFn: loadAllBooks,
    enabled: open,
  })

  function handleOpen() {
    const box = logo.current?.getBoundingClientRect()
    if (box) setOrigin({ x: box.left + box.width / 2, y: box.top + box.height / 2, size: box.width })
    setDragging(true)
    setOpen(true)
  }

  return (
    <>
      <button
        ref={logo}
        type="button"
        onClick={handleOpen}
        aria-haspopup="dialog"
        aria-label="Xem tất cả sách"
        title="Xem tất cả sách"
        className={cn(
          "cursor-pointer rounded-full transition duration-200 focus-visible:outline-4 focus-visible:outline-offset-2 focus-visible:outline-white motion-safe:hover:scale-108 motion-safe:active:scale-95",
          className,
          dragging && "opacity-0 transition-none",
        )}
      >
        <img src="/logo-dhdt.png" alt="" className="size-full" />
      </button>

      <Dialog
        open={open}
        onOpenChange={setOpen}
        onOpenChangeComplete={(isOpen) => {
          if (!isOpen) setDragging(false)
        }}
      >
        <DialogPortal>
          <DialogPrimitive.Popup
            finalFocus={logo}
            style={
              {
                "--x": `${origin.x}px`,
                "--y": `${origin.y}px`,
                "--size": `${origin.size}px`,
              } as CSSProperties
            }
            className="book-curtain fixed inset-0 z-50 overflow-hidden outline-none"
          >
            <div
              className="book-curtain-sheet flex size-full flex-col bg-sky-100"
              style={{ clipPath: clips.sheet }}
            >
              <header className="border-b-4 border-[#db261e] bg-[#0069ad] text-white">
                <div className="mx-auto flex w-full max-w-6xl items-center gap-3 px-4 py-3 sm:px-6">
                  <img src="/logo-dhdt.png" alt="" className="size-11 rounded-full bg-white p-0.5" />
                  <div className="min-w-0 flex-1">
                    <DialogTitle className="text-lg font-bold">Tất cả sách</DialogTitle>
                    {data && <p className="mt-1 text-sm">{data.length} đầu sách trong thư viện</p>}
                  </div>
                  <DialogClose
                    render={
                      <Button
                        variant="ghost"
                        className="size-10 text-white hover:bg-white/15 hover:text-white"
                      />
                    }
                  >
                    <XIcon className="size-5" />
                    <span className="sr-only">Đóng</span>
                  </DialogClose>
                </div>
              </header>

              <div className="flex-1 overflow-y-auto overscroll-contain">
                <div className="mx-auto w-full max-w-6xl p-4 sm:p-6">
                  {isError ? (
                    <div className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                      Không tải được danh sách sách. Kiểm tra API rồi thử lại.
                      <Button variant="outline" size="sm" className="ml-3" onClick={() => refetch()}>
                        Thử lại
                      </Button>
                    </div>
                  ) : data?.length === 0 ? (
                    <p className="rounded-xl border border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500">
                      Thư viện chưa có sách trong danh mục.
                    </p>
                  ) : (
                    <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 sm:gap-5 lg:grid-cols-4">
                      {isPending
                        ? Array.from({ length: 8 }, (_, i) => (
                            <div key={i} className="aspect-3/4 animate-pulse rounded-xl bg-white/70" />
                          ))
                        : data.map((book) => <BookCard key={book.Id} book={book} />)}
                    </div>
                  )}
                </div>
              </div>
            </div>
            <div aria-hidden="true" className="book-curtain-band" style={{ clipPath: clips.band }} />
            <img aria-hidden="true" src="/logo-dhdt.png" alt="" className="book-curtain-logo" />
          </DialogPrimitive.Popup>
        </DialogPortal>
      </Dialog>
    </>
  )
}
