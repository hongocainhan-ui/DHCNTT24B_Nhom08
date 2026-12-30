import { ShoppingBasket } from "lucide-react"
import { Link } from "react-router-dom"
import { toast } from "sonner"
import { Button, buttonVariants } from "@/components/ui/button"
import { useCartStore, type CartBook } from "@/stores/cart"

/** Nút "Đặt mượn" ở trang chi tiết sách; sách đã trong giỏ thì đổi thành link mở giỏ. */
export function AddToCartButton({ book, available }: { book: CartBook; available: number }) {
  const inCart = useCartStore((state) => state.books.some((b) => b.id === book.id))
  const add = useCartStore((state) => state.add)

  if (inCart) {
    return (
      <Link to="/my/cart" className={buttonVariants({ variant: "outline", size: "lg" })}>
        <ShoppingBasket /> Đã trong giỏ, mở giỏ
      </Link>
    )
  }

  return (
    <Button
      size="lg"
      disabled={available === 0}
      onClick={() => {
        add(book)
        toast.success(`Đã thêm "${book.title}" vào giỏ.`)
      }}
    >
      <ShoppingBasket /> {available === 0 ? "Hết bản sẵn sàng" : "Đặt mượn"}
    </Button>
  )
}
