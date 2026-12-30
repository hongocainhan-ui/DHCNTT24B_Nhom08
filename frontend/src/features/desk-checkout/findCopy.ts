import { bookApi } from "@/api/books"
import { circulationApi } from "@/api/circulation"

export interface ScannedCopy {
  barcode: string
  bookId: string
  title: string
}

const STATUS_REASON: Record<string, string> = {
  OnHold: "đang được giữ chỗ cho phiếu đặt trước",
  Borrowed: "đang có người mượn",
  Withdrawn: "đã loại khỏi lưu thông",
}

/**
 * Tra bản sao theo mã vạch trước khi đưa vào danh sách mượn. Mã vạch = mã sách + số thứ tự
 * (TL-000002-01), nên tìm đầu sách theo mã rồi lấy đúng bản sao. Backend vẫn kiểm tra lại khi xác nhận.
 */
export async function findCopy(rawBarcode: string): Promise<ScannedCopy> {
  const barcode = rawBarcode.trim().toUpperCase()
  const bookCode = barcode.slice(0, Math.max(0, barcode.lastIndexOf("-")))

  if (bookCode) {
    const { Items } = await bookApi.list({ q: bookCode, pageSize: 100 })
    const book = Items.find((b) => b.Code.toUpperCase() === bookCode)
    const copy = book && (await bookApi.getById(book.Id)).Copies.find((c) => c.Barcode === barcode)
    if (book && copy) {
      if (copy.Status !== "Available") {
        throw new Error(`${barcode} "${book.Title}" ${STATUS_REASON[copy.Status] ?? "không sẵn sàng"}.`)
      }
      return { barcode, bookId: book.Id, title: book.Title }
    }
  }

  // Không thấy trong danh mục công khai (vd. đầu sách bị ẩn): hỏi API quầy trả để báo đúng lý do.
  const loan = await circulationApi.lookup(barcode)
  throw new Error(`${barcode} "${loan.title}" đang có người mượn.`)
}
