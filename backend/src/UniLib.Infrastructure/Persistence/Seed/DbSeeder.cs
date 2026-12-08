using Microsoft.EntityFrameworkCore;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Infrastructure.Persistence.Seed;

/// <summary>
/// Dữ liệu mẫu cho môi trường Development. Chỉ chạy khi bảng users còn trống.
/// Ngày tháng tính tương đối theo "hôm nay" (giờ Việt Nam) để lần chạy nào cũng có đúng các tình huống demo.
///
/// Tài khoản mẫu (mật khẩu chỉ dùng khi chạy trên máy, KHÔNG dùng thật):
///   Quản trị viên : admin@unilib.local      / Admin@123
///   Thủ thư       : thuthu1@unilib.local    / Thuthu@123  (thuthu2 tương tự)
///   Bạn đọc       : &lt;mã bạn đọc&gt;@unilib.local / Docgia@123 — vd. sv001@unilib.local
///
/// Tình huống bạn đọc:
///   SV001 An     — thẻ Hoạt động, chưa mượn gì      → demo R1/R4: mượn 5 cuốn, cuốn thứ 6 báo BR-21
///   SV002 Bình   — thẻ Hoạt động, đang giữ 4 cuốn    → mượn thêm 1 được, thêm 2 báo BR-21
///   SV003 Cường  — thẻ Hoạt động, 1 cuốn quá hạn 6 ngày chưa trả → bị chặn mượn (BR-22); demo trả trễ R2/R5
///   SV004 Dung   — thẻ Hết hạn                       → quét QR báo "Thẻ hết hạn" (BR-43), demo gia hạn thẻ (BR-44)
///   GV001 Em     — thẻ Bị khóa                        → quét QR báo "Thẻ bị khóa"
///   SV005 Phương — đã trả trễ 3 ngày, còn nợ 3.000đ   → bị chặn mượn đến khi thủ thư bấm "Đã thu" (BR-34)
///   SV006 Gia    — tự đăng ký, chưa có thẻ           → demo cấp thẻ (R6, BR-02)
/// Sách "Clean Code" có đầu sách nhưng chưa có bản sao → demo R3: lập phiếu nhập 3 bản sao rồi in nhãn.
/// </summary>
public static class DbSeeder
{
    private const string AdminPassword = "Admin@123";
    private const string LibrarianPassword = "Thuthu@123";
    private const string ReaderPassword = "Docgia@123";

    private static readonly TimeZoneInfo VietnamTime = FindVietnamTimeZone();

    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct)) return;

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, VietnamTime));
        var year = today.Year;

        // ---------- Tài khoản ----------
        var admin = new Admin
        {
            Email = "admin@unilib.local", FullName = "Quản trị viên", StaffCode = "AD001",
            PasswordHash = Hash(AdminPassword),
        };
        var librarian1 = new Librarian
        {
            Email = "thuthu1@unilib.local", FullName = "Nguyễn Thị Hoa", StaffCode = "TT001",
            PasswordHash = Hash(LibrarianPassword),
        };
        var librarian2 = new Librarian
        {
            Email = "thuthu2@unilib.local", FullName = "Trần Văn Nam", StaffCode = "TT002",
            PasswordHash = Hash(LibrarianPassword),
        };

        var readerHash = Hash(ReaderPassword);
        Reader NewReader(string code, string name, string phone) => new()
        {
            ReaderCode = code, FullName = name, Phone = phone,
            Email = $"{code.ToLowerInvariant()}@unilib.local", PasswordHash = readerHash,
        };
        var an = NewReader("SV001", "Nguyễn Văn An", "0901000001");
        var binh = NewReader("SV002", "Trần Thị Bình", "0901000002");
        var cuong = NewReader("SV003", "Lê Hoàng Cường", "0901000003");
        var dung = NewReader("SV004", "Phạm Thu Dung", "0901000004");
        var em = NewReader("GV001", "Hoàng Minh Em", "0901000005");
        var phuong = NewReader("SV005", "Vũ Thị Phương", "0901000006");
        var gia = NewReader("SV006", "Đặng Quốc Gia", "0901000007");

        db.AddRange(admin, librarian1, librarian2, an, binh, cuong, dung, em, phuong, gia);

        // ---------- Thẻ QR ----------
        var cardSeqByYear = new Dictionary<int, int>(); // số thẻ đánh lại từ 1 mỗi năm
        LibraryCard IssueCard(Reader reader, DateOnly issuedAt)
        {
            var card = new LibraryCard
            {
                Reader = reader,
                CardNo = $"LC-{issuedAt.Year}-{NextSeq(cardSeqByYear, issuedAt.Year):D6}",
                IssuedAt = issuedAt,
                ExpiresAt = issuedAt.AddMonths(12),
                Status = CardStatus.Active,
                QrVersion = 1,
            };
            card.Events.Add(new CardEvent
            {
                Action = CardAction.Issue, NewExpiresAt = card.ExpiresAt, ByUserId = librarian1.Id,
                Note = "Cấp thẻ lần đầu",
            });
            db.Add(card);
            return card;
        }

        var anCard = IssueCard(an, today.AddDays(-30));
        var binhCard = IssueCard(binh, today.AddMonths(-3));
        var cuongCard = IssueCard(cuong, today.AddMonths(-5));
        var phuongCard = IssueCard(phuong, today.AddMonths(-2));

        var dungCard = IssueCard(dung, today.AddMonths(-13)); // đã quá hạn 1 tháng
        dungCard.Status = CardStatus.Expired;
        dungCard.Events.Add(new CardEvent
        {
            Action = CardAction.Expire, OldExpiresAt = dungCard.ExpiresAt, Note = "CardExpiryJob: thẻ quá hạn",
        });

        var emCard = IssueCard(em, today.AddMonths(-6));
        emCard.Status = CardStatus.Locked;
        emCard.LockReason = "Bạn đọc báo mất thẻ, chờ cấp lại";
        emCard.Events.Add(new CardEvent
        {
            Action = CardAction.Lock, ByUserId = librarian1.Id, Note = emCard.LockReason,
        });
        // Gia (SV006) chưa có thẻ.

        // ---------- Danh mục ----------
        var cats = new Dictionary<string, Category>
        {
            ["cntt"] = new() { Name = "Công nghệ thông tin", Description = "Lập trình, phần mềm, dữ liệu" },
            ["vh"] = new() { Name = "Văn học", Description = "Tiểu thuyết, truyện ngắn" },
            ["kt"] = new() { Name = "Kinh tế", Description = "Kinh tế, quản trị, tài chính" },
            ["kn"] = new() { Name = "Kỹ năng sống" },
            ["kh"] = new() { Name = "Khoa học - Lịch sử" },
        };
        var pubs = new Dictionary<string, Publisher>
        {
            ["tre"] = new() { Name = "NXB Trẻ" },
            ["kimdong"] = new() { Name = "NXB Kim Đồng" },
            ["tonghop"] = new() { Name = "NXB Tổng hợp TP.HCM" },
            ["ph"] = new() { Name = "Prentice Hall" },
            ["aw"] = new() { Name = "Addison-Wesley" },
            ["oreilly"] = new() { Name = "O'Reilly Media" },
        };
        var authors = new Dictionary<string, Author>
        {
            ["martin"] = new() { Name = "Robert C. Martin" },
            ["fowler"] = new() { Name = "Martin Fowler" },
            ["evans"] = new() { Name = "Eric Evans" },
            ["hunt"] = new() { Name = "Andrew Hunt" },
            ["thomas"] = new() { Name = "David Thomas" },
            ["gof1"] = new() { Name = "Erich Gamma" },
            ["gof2"] = new() { Name = "Richard Helm" },
            ["kleppmann"] = new() { Name = "Martin Kleppmann" },
            ["nna"] = new() { Name = "Nguyễn Nhật Ánh" },
            ["tohoai"] = new() { Name = "Tô Hoài" },
            ["namcao"] = new() { Name = "Nam Cao" },
            ["coelho"] = new() { Name = "Paulo Coelho" },
            ["carnegie"] = new() { Name = "Dale Carnegie" },
            ["harari"] = new() { Name = "Yuval Noah Harari" },
        };
        var shelves = new Dictionary<string, Shelf>
        {
            ["A1"] = new() { Code = "A1", Description = "Tầng 1 - CNTT" },
            ["A2"] = new() { Code = "A2", Description = "Tầng 1 - CNTT" },
            ["B1"] = new() { Code = "B1", Description = "Tầng 1 - Văn học" },
            ["B2"] = new() { Code = "B2", Description = "Tầng 1 - Văn học" },
            ["C1"] = new() { Code = "C1", Description = "Tầng 2 - Kinh tế, Kỹ năng" },
            ["C2"] = new() { Code = "C2", Description = "Tầng 2 - Khoa học, Lịch sử" },
        };
        db.AddRange(cats.Values);
        db.AddRange(pubs.Values);
        db.AddRange(authors.Values);
        db.AddRange(shelves.Values);

        // ---------- Đầu sách + bản sao ----------
        var importReceipt = new StockReceipt
        {
            Code = $"PN-{year}-000001", Type = StockReceiptType.Import, CreatedById = librarian1.Id,
            Note = "Nhập kho ban đầu",
        };
        db.Add(importReceipt);

        var bookSeq = 0;
        var books = new List<Book>();
        Book AddBook(string title, string? isbn, string cat, string? pub, int? year, int? pages,
            decimal price, string shelf, int copies, params string[] authorKeys)
        {
            var book = new Book
            {
                Code = $"TL-{++bookSeq:D6}", Title = title, Isbn = isbn,
                Category = cats[cat], Publisher = pub is null ? null : pubs[pub],
                PublishYear = year, PageCount = pages, CoverPrice = price,
            };
            foreach (var key in authorKeys) book.Authors.Add(authors[key]);
            for (var i = 1; i <= copies; i++)
            {
                var copy = new BookCopy
                {
                    Barcode = $"{book.Code}-{i:D2}", Shelf = shelves[shelf],
                    Condition = CopyCondition.Good, Status = CopyStatus.Available,
                };
                book.Copies.Add(copy);
                importReceipt.Items.Add(new StockReceiptItem { BookCopy = copy });
            }
            books.Add(book);
            db.Add(book);
            return book;
        }

        // Demo R3: Clean Code chưa có bản sao, sẽ lập phiếu nhập 3 bản khi demo.
        AddBook("Clean Code", "9780132350884", "cntt", "ph", 2008, 464, 450_000, "A1", 0, "martin");
        var refactoring = AddBook("Refactoring", "9780134757599", "cntt", "aw", 2018, 448, 520_000, "A1", 3, "fowler");
        var ddd = AddBook("Domain-Driven Design", "9780321125217", "cntt", "aw", 2003, 560, 600_000, "A1", 2, "evans");
        var pragmatic = AddBook("The Pragmatic Programmer", "9780135957059", "cntt", "aw", 2019, 352, 480_000, "A2", 3, "hunt", "thomas");
        var gof = AddBook("Design Patterns", "9780201633610", "cntt", "aw", 1994, 395, 550_000, "A2", 3, "gof1", "gof2");
        var cleanArch = AddBook("Clean Architecture", "9780134494166", "cntt", "ph", 2017, 432, 470_000, "A2", 2, "martin");
        var ddia = AddBook("Designing Data-Intensive Applications", "9781449373320", "cntt", "oreilly", 2017, 616, 650_000, "A2", 2, "kleppmann");
        var matBiec = AddBook("Mắt biếc", "9786041083758", "vh", "tre", 2019, 300, 110_000, "B1", 4, "nna");
        var hoaVang = AddBook("Tôi thấy hoa vàng trên cỏ xanh", "9786041074824", "vh", "tre", 2018, 378, 125_000, "B1", 4, "nna");
        var deMen = AddBook("Dế Mèn phiêu lưu ký", "9786042088486", "vh", "kimdong", 2020, 144, 45_000, "B2", 3, "tohoai");
        var chiPheo = AddBook("Chí Phèo", null, "vh", "tonghop", 2016, 180, 60_000, "B2", 2, "namcao");
        AddBook("Nhà giả kim", "9786045600166", "vh", "tonghop", 2020, 228, 79_000, "B2", 3, "coelho");
        var dacNhanTam = AddBook("Đắc nhân tâm", "9786045891113", "kn", "tonghop", 2021, 320, 86_000, "C1", 4, "carnegie");
        AddBook("Sapiens: Lược sử loài người", "9786045588785", "kh", "tonghop", 2019, 560, 189_000, "C2", 2, "harari");

        // ---------- Mượn trả mẫu ----------
        var loanSeq = 0;
        LoanRequest NewLoan(Reader reader, LibraryCard card, LoanStatus status) => new()
        {
            Code = $"LN-{year}-{++loanSeq:D6}", Reader = reader, Card = card,
            Channel = LoanChannel.Counter, Status = status, CreatedById = librarian1.Id,
        };
        LoanItem Lend(LoanRequest loan, Book book, int copyNo, DateOnly borrowDate)
        {
            var copy = book.Copies.Single(c => c.Barcode == $"{book.Code}-{copyNo:D2}");
            copy.Status = CopyStatus.Borrowed;
            book.BorrowCount++;
            var item = new LoanItem
            {
                BookCopy = copy, BorrowDate = borrowDate, DueDate = borrowDate.AddDays(14),
            };
            loan.Items.Add(item);
            return item;
        }

        // Bình đang giữ 4 cuốn, còn hạn.
        var binhLoan = NewLoan(binh, binhCard, LoanStatus.Borrowing);
        var binhBorrowed = today.AddDays(-5);
        Lend(binhLoan, refactoring, 1, binhBorrowed);
        Lend(binhLoan, pragmatic, 1, binhBorrowed);
        Lend(binhLoan, matBiec, 1, binhBorrowed);
        Lend(binhLoan, dacNhanTam, 1, binhBorrowed);
        db.Add(binhLoan);

        // Cường mượn 20 ngày trước → quá hạn 6 ngày, chưa trả.
        var cuongLoan = NewLoan(cuong, cuongCard, LoanStatus.Borrowing);
        Lend(cuongLoan, ddd, 1, today.AddDays(-20));
        db.Add(cuongLoan);

        // Phương đã trả trễ 3 ngày → phạt 3.000đ chưa nộp. Bản sao đã về kệ.
        var phuongLoan = NewLoan(phuong, phuongCard, LoanStatus.Returned);
        var phuongItem = Lend(phuongLoan, hoaVang, 1, today.AddDays(-25));
        phuongItem.ReturnDate = phuongItem.DueDate!.Value.AddDays(3);
        phuongItem.ConditionAfter = CopyCondition.Good;
        phuongItem.ReceivedById = librarian2.Id;
        phuongItem.BookCopy.Status = CopyStatus.Available;
        db.Add(phuongLoan);
        db.Add(new Fine
        {
            LoanItem = phuongItem, Reader = phuong, Type = FineType.Late, OverdueDays = 3,
            Amount = 3 * 1000m, IsPaid = false,
        });

        // An đã từng mượn và trả đúng hạn (có lịch sử để xem).
        var anLoan = NewLoan(an, anCard, LoanStatus.Returned);
        var anItem = Lend(anLoan, deMen, 1, today.AddDays(-20));
        anItem.ReturnDate = anItem.BorrowDate!.Value.AddDays(10);
        anItem.ConditionAfter = CopyCondition.Good;
        anItem.ReceivedById = librarian1.Id;
        anItem.BookCopy.Status = CopyStatus.Available;
        db.Add(anLoan);

        // Một bản sao hư nặng đã thanh lý, để có dữ liệu phiếu thanh lý (BR-12, BR-15).
        var chiPheoCopy = chiPheo.Copies.Single(c => c.Barcode == $"{chiPheo.Code}-02");
        chiPheoCopy.Condition = CopyCondition.HeavyDamage;
        chiPheoCopy.Status = CopyStatus.Withdrawn;
        var withdrawReceipt = new StockReceipt
        {
            Code = $"PTL-{year}-000001", Type = StockReceiptType.Withdraw, CreatedById = librarian1.Id,
            Note = "Thanh lý sách hư",
        };
        withdrawReceipt.Items.Add(new StockReceiptItem { BookCopy = chiPheoCopy, Reason = "Rách, mất nhiều trang" });
        db.Add(withdrawReceipt);

        // ---------- Cache số lượng trên đầu sách (BR-13) ----------
        foreach (var book in books)
        {
            book.AvailableQty = book.Copies.Count(c => c.Status == CopyStatus.Available);
            book.BorrowedQty = book.Copies.Count(c => c.Status == CopyStatus.Borrowed);
            book.WithdrawnQty = book.Copies.Count(c => c.Status == CopyStatus.Withdrawn);
            book.TotalQty = book.Copies.Count - book.WithdrawnQty;
        }

        await db.SaveChangesAsync(ct);
    }

    private static int NextSeq(Dictionary<int, int> seqByYear, int year) =>
        seqByYear[year] = seqByYear.GetValueOrDefault(year) + 1;

    private static string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);

    private static TimeZoneInfo FindVietnamTimeZone()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var tz)) return tz;
        }
        return TimeZoneInfo.CreateCustomTimeZone("UTC+7", TimeSpan.FromHours(7), "UTC+7", "UTC+7");
    }
}
