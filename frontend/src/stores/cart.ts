import { create } from "zustand"
import { createJSONStorage, persist } from "zustand/middleware"

export interface CartBook {
  id: string
  code: string
  title: string
}

interface CartState {
  books: CartBook[]
  add: (book: CartBook) => void
  remove: (id: string) => void
  clear: () => void
}

/** Giỏ đặt mượn (BR-24). Lưu trong sessionStorage: đóng tab là hết, không lẫn sang người dùng sau. */
export const useCartStore = create<CartState>()(
  persist(
    (set) => ({
      books: [],
      add: (book) =>
        set((state) =>
          state.books.some((b) => b.id === book.id) ? state : { books: [...state.books, book] },
        ),
      remove: (id) => set((state) => ({ books: state.books.filter((b) => b.id !== id) })),
      clear: () => set({ books: [] }),
    }),
    { name: "unilib.cart", storage: createJSONStorage(() => sessionStorage) },
  ),
)
