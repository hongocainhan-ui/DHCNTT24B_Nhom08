import type { BookListItemDto } from "@/api/books"

interface Cover {
  src: string
  /** Phần ảnh được giữ lại khi cắt cho vừa khung (CSS object-position). */
  position: string
}

/** Ảnh bìa đặt sẵn trong public/covers, theo mã sách; dùng khi đầu sách chưa có CoverUrl. */
const LOCAL_COVERS: Record<string, Cover> = {
  "TL-000001": { src: "/covers/TL-000001.jpg", position: "100% 0%" },
  "TL-000002": { src: "/covers/TL-000002.jpg", position: "100% 0%" },
  "TL-000003": { src: "/covers/TL-000003.jpg", position: "100% 0%" },
  "TL-000004": { src: "/covers/TL-000004.jpg", position: "100% 0%" },
  "TL-000005": { src: "/covers/TL-000005.jpg", position: "100% 0%" },
  "TL-000006": { src: "/covers/TL-000006.jpg", position: "100% 0%" },
  "TL-000007": { src: "/covers/TL-000007.jpg", position: "100% 0%" },
  "TL-000008": { src: "/covers/TL-000008.jpg", position: "50% 4%" },
  "TL-000009": { src: "/covers/TL-000009.jpg", position: "100% 0%" },
  "TL-000010": { src: "/covers/TL-000010.jpg", position: "50% 0%" },
  "TL-000011": { src: "/covers/TL-000011.jpg", position: "100% 50%" },
  "TL-000012": { src: "/covers/TL-000012.jpg", position: "50% 100%" },
  "TL-000013": { src: "/covers/TL-000013-bia.jpg", position: "50% 50%" },
  "TL-000014": { src: "/covers/TL-000014.jpg", position: "100% 0%" },
}

export function coverOf(book: BookListItemDto): Cover | undefined {
  return book.CoverUrl ? { src: book.CoverUrl, position: "50% 50%" } : LOCAL_COVERS[book.Code]
}
