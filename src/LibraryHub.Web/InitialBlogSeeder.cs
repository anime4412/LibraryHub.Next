using LibraryHub.Domain;
using LibraryHub.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Web;

public static class InitialBlogSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<LibraryDbContext>();
        if (!db.Database.IsRelational()) return;

        var userManager = services.GetRequiredService<UserManager<LibraryUser>>();
        var admin = await userManager.FindByEmailAsync("admin@library.com");
        var librarian = await userManager.FindByEmailAsync("librarian@library.com");
        var reader = await userManager.FindByEmailAsync("reader@library.com");

        var fallbackUser = admin ?? librarian ?? reader ?? await db.Users.FirstOrDefaultAsync();
        if (fallbackUser is null) return;

        var adminAccount = admin ?? fallbackUser;
        var librarianAccount = librarian ?? fallbackUser;
        var readerAccount = reader ?? fallbackUser;

        if (await db.BlogPosts.AnyAsync())
        {
            await SeedInitialLikesIfEmptyAsync(db, adminAccount, librarianAccount, readerAccount);
            return;
        }

        var books = await db.Books.AsNoTracking()
            .Where(b => !b.IsDeleted)
            .OrderBy(b => b.Id)
            .ToListAsync();

        Book? PickBook(string keyword, int fallbackIndex) =>
            books.FirstOrDefault(b => b.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            ?? (books.Count > fallbackIndex ? books[fallbackIndex] : books.FirstOrDefault());

        var bookSelfHelp = PickBook("Subconscious", 0);
        var bookSciFi = PickBook("2001", 1) ?? PickBook("Foundation", 1);
        var bookTech = PickBook("Hackers", 2) ?? PickBook("Caves of Steel", 2);
        var bookClassic = PickBook("Dorian", 3) ?? PickBook("Roadside", 3);

        var now = DateTimeOffset.UtcNow;

        var post1 = new BlogPost
        {
            AuthorAccountId = librarianAccount.Id,
            AuthorDisplayName = "Lê Văn Hùng",
            AuthorRoleLabel = "Thủ thư",
            Topic = "Câu lạc bộ đọc",
            Title = "Phòng đọc tuần này: Thói quen 20 phút mỗi tối & Sức mạnh tiềm thức",
            Content = "Chào cả nhà LibraryHub!\n\nTuần này câu lạc bộ đọc chọn chủ đề xây dựng thói quen đọc bền vững trước khi ngủ. Mình thấy rất nhiều bạn độc giả mượn cuốn \"The Power of Your Subconscious Mind\" và để lại phản hồi rất tích cực.\n\nMỗi bài Blog trên LibraryHub đều mở sẵn một phòng thảo luận trực tuyến riêng ngay bên cạnh — mọi người hãy vào chia sẻ đoạn trích tâm đắc hoặc kinh nghiệm duy trì lịch đọc mỗi ngày nhé!",
            BookId = bookSelfHelp?.Id,
            IsPinned = true,
            ViewCount = 42,
            LikeCount = 12,
            MessageCount = 4,
            CreatedAt = now.AddHours(-18),
            LastActivityAt = now.AddMinutes(-24)
        };

        var post2 = new BlogPost
        {
            AuthorAccountId = readerAccount.Id,
            AuthorDisplayName = "Lê Phú An",
            AuthorRoleLabel = "Độc giả",
            Topic = "Review sách",
            Title = "Review nhanh dòng Khoa học Viễn tưởng kinh điển trên kệ 3D LibraryHub",
            Content = "Vừa mượn xong cuốn khoa học viễn tưởng từ kệ 3D trang chủ và đọc một mạch suốt cuối tuần.\n\nĐiểm mình thích nhất là cách tác giả xây dựng trí tuệ nhân tạo và bối cảnh không gian rất có chiều sâu, không hề bị cũ dù viết từ nhiều thập kỷ trước. Bạn nào thích thể loại Sci-Fi cổ điển vào phòng chat bên này bàn luận các chi tiết kết truyện với mình nha (nhớ cảnh báo spoiler nhẹ trước khi bàn chương cuối!).",
            BookId = bookSciFi?.Id,
            IsPinned = false,
            ViewCount = 29,
            LikeCount = 8,
            MessageCount = 3,
            CreatedAt = now.AddHours(-10),
            LastActivityAt = now.AddMinutes(-45)
        };

        var post3 = new BlogPost
        {
            AuthorAccountId = adminAccount.Id,
            AuthorDisplayName = "Nguyễn Hoàng Long",
            AuthorRoleLabel = "Quản trị viên",
            Topic = "Gợi ý đọc",
            Title = "Góc dân Công nghệ & Tư duy hệ thống: Nên mượn cuốn nào trước?",
            Content = "Nhiều bạn sinh viên CNTT khi mới mở thẻ thư viện hay hỏi nên bắt đầu đọc sách công nghệ từ đâu để vừa dễ tiếp thu vừa có cảm hứng lập trình.\n\nMình tạo riêng phòng thảo luận này để mọi người đề xuất lộ trình đọc theo từng mảng (lịch sử máy tính, thuật toán, an toàn thông tin, thiết kế phần mềm). Các bạn đang học năm 1–4 cứ nhắn mục tiêu của mình vào đoạn chat, mọi người cùng gợi ý đầu sách có sẵn trên kho nhé.",
            BookId = bookTech?.Id,
            IsPinned = false,
            ViewCount = 35,
            LikeCount = 9,
            MessageCount = 3,
            CreatedAt = now.AddHours(-6),
            LastActivityAt = now.AddHours(-1)
        };

        var post4 = new BlogPost
        {
            AuthorAccountId = readerAccount.Id,
            AuthorDisplayName = "Lê Phú An",
            AuthorRoleLabel = "Độc giả",
            Topic = "Góc hỏi đáp",
            Title = "Tìm bạn đọc cùng cuối tuần & trao đổi ghi chú sách văn học kinh điển",
            Content = "Cuối tuần này mình định mượn thêm vài cuốn văn học kinh điển để đọc chậm và ghi chú lại các nhân vật ấn tượng.\n\nCó bạn nào muốn lập nhóm đọc cùng tiến độ khoảng 3 chương mỗi ngày rồi tối vào phòng chat này trao đổi cảm nhận không? Ai quan tâm cứ để lại một tin nhắn ở khung thảo luận bên phải nhé!",
            BookId = bookClassic?.Id,
            IsPinned = false,
            ViewCount = 19,
            LikeCount = 5,
            MessageCount = 3,
            CreatedAt = now.AddHours(-3),
            LastActivityAt = now.AddMinutes(-15)
        };

        db.BlogPosts.AddRange(post1, post2, post3, post4);
        await db.SaveChangesAsync();

        var messages = new List<BlogChatMessage>
        {
            new()
            {
                BlogPostId = post1.Id,
                SenderAccountId = readerAccount.Id,
                SenderDisplayName = "Lê Phú An",
                SenderRoleLabel = "Độc giả",
                Content = "Em vừa đặt mượn cuốn này chiều nay luôn ạ! Đặt mục tiêu mỗi tối tắt điện thoại 20 phút đọc sách trước khi ngủ.",
                CreatedAt = now.AddHours(-5)
            },
            new()
            {
                BlogPostId = post1.Id,
                SenderAccountId = librarianAccount.Id,
                SenderDisplayName = "Lê Văn Hùng",
                SenderRoleLabel = "Thủ thư",
                Content = "Tuyệt quá An ơi! Quầy đã duyệt phiếu rồi đó, mai ghé nhận sách nhớ mang mã phiếu QR để thủ thư quét nhanh trong 3 giây nhé.",
                CreatedAt = now.AddHours(-4)
            },
            new()
            {
                BlogPostId = post1.Id,
                SenderAccountId = adminAccount.Id,
                SenderDisplayName = "Nguyễn Hoàng Long",
                SenderRoleLabel = "Quản trị viên",
                Content = "Chào mừng mọi người tới tính năng Blog & Phòng thảo luận trực tuyến mới! Mỗi bài viết sẽ là một phòng chat độc lập để các nhóm bạn đọc trao đổi thoải mái.",
                CreatedAt = now.AddHours(-2)
            },
            new()
            {
                BlogPostId = post1.Id,
                SenderAccountId = readerAccount.Id,
                SenderDisplayName = "Lê Phú An",
                SenderRoleLabel = "Độc giả",
                Content = "Giao diện chat trực tuyến mượt quá, bấm gắn sách là bạn khác bấm thêm vào giỏ mượn được luôn!",
                CreatedAt = now.AddMinutes(-24)
            },

            new()
            {
                BlogPostId = post2.Id,
                SenderAccountId = librarianAccount.Id,
                SenderDisplayName = "Lê Văn Hùng",
                SenderRoleLabel = "Thủ thư",
                Content = "Kệ khoa học viễn tưởng đợt này còn khá đủ bản in đẹp, bạn nào đọc xong có thể thử tiếp bộ Foundation Trilogy nữa nha.",
                CreatedAt = now.AddHours(-6)
            },
            new()
            {
                BlogPostId = post2.Id,
                SenderAccountId = readerAccount.Id,
                SenderDisplayName = "Lê Phú An",
                SenderRoleLabel = "Độc giả",
                Content = "Cảm ơn anh Hùng, em vừa bỏ Foundation vào danh sách yêu thích để tuần sau mượn tiếp ạ.",
                CreatedAt = now.AddHours(-2)
            },
            new()
            {
                BlogPostId = post2.Id,
                SenderAccountId = adminAccount.Id,
                SenderDisplayName = "Nguyễn Hoàng Long",
                SenderRoleLabel = "Quản trị viên",
                Content = "Đoạn mô tả máy tính HAL trong 2001 đọc lại ở thời đại AI bây giờ thấy tác giả nhìn xa thật sự.",
                CreatedAt = now.AddMinutes(-45)
            },

            new()
            {
                BlogPostId = post3.Id,
                SenderAccountId = readerAccount.Id,
                SenderDisplayName = "Lê Phú An",
                SenderRoleLabel = "Độc giả",
                Content = "Em đang học năm 2 muốn đọc cuốn nào kể chuyện thực tế về văn hóa kỹ sư phần mềm, cuốn Hackers đính kèm có dễ đọc không anh?",
                CreatedAt = now.AddHours(-4)
            },
            new()
            {
                BlogPostId = post3.Id,
                SenderAccountId = adminAccount.Id,
                SenderDisplayName = "Nguyễn Hoàng Long",
                SenderRoleLabel = "Quản trị viên",
                Content = "Rất cuốn luôn An! Sách viết theo phong cách kể chuyện lịch sử từ phòng lab MIT tới thung lũng Silicon, đọc giải trí mà có thêm nhiều góc nhìn kỹ thuật.",
                CreatedAt = now.AddHours(-2)
            },
            new()
            {
                BlogPostId = post3.Id,
                SenderAccountId = librarianAccount.Id,
                SenderDisplayName = "Lê Văn Hùng",
                SenderRoleLabel = "Thủ thư",
                Content = "Kho hiện vẫn còn sách sẵn sàng cho mượn, các bạn có thể bấm nút + Giỏ mượn ngay ở thẻ sách bên cạnh.",
                CreatedAt = now.AddHours(-1)
            },

            new()
            {
                BlogPostId = post4.Id,
                SenderAccountId = librarianAccount.Id,
                SenderDisplayName = "Lê Văn Hùng",
                SenderRoleLabel = "Thủ thư",
                Content = "Ý tưởng nhóm đọc 3 chương/ngày rất hay! Thư viện ủng hộ các bạn lập nhóm đọc theo từng chủ đề trên Blog này.",
                CreatedAt = now.AddHours(-2)
            },
            new()
            {
                BlogPostId = post4.Id,
                SenderAccountId = readerAccount.Id,
                SenderDisplayName = "Lê Phú An",
                SenderRoleLabel = "Độc giả",
                Content = "Cảm ơn anh! Tối thứ 7 lúc 20h mình sẽ bắt đầu tóm tắt chương 1–3 ngay tại phòng chat này nhé mọi người.",
                CreatedAt = now.AddMinutes(-15)
            },
            new()
            {
                BlogPostId = post4.Id,
                SenderAccountId = adminAccount.Id,
                SenderDisplayName = "Nguyễn Hoàng Long",
                SenderRoleLabel = "Quản trị viên",
                Content = "Hẹn tối thứ 7 vào nghe mọi người thảo luận cùng nha!",
                CreatedAt = now.AddMinutes(-10)
            }
        };

        db.BlogChatMessages.AddRange(messages);
        await db.SaveChangesAsync();

        await SeedInitialLikesIfEmptyAsync(db, adminAccount, librarianAccount, readerAccount);
    }

    private static async Task SeedInitialLikesIfEmptyAsync(
        LibraryDbContext db,
        LibraryUser adminAccount,
        LibraryUser librarianAccount,
        LibraryUser readerAccount)
    {
        if (await db.BlogPostLikes.AnyAsync()) return;
        var posts = await db.BlogPosts.AsNoTracking()
            .Where(p => !p.IsDeleted)
            .OrderBy(p => p.Id)
            .Take(4)
            .ToListAsync();
        if (posts.Count == 0) return;

        var likes = new List<BlogPostLike>();
        void TryAddLike(int postId, Guid accountId)
        {
            if (likes.Any(x => x.BlogPostId == postId && x.AccountId == accountId)) return;
            likes.Add(new BlogPostLike { BlogPostId = postId, AccountId = accountId });
        }

        // Seed real liker records; leave Post 1 unliked by reader@library.com so 1-click demo increments it cleanly
        TryAddLike(posts[0].Id, adminAccount.Id);
        TryAddLike(posts[0].Id, librarianAccount.Id);
        if (posts.Count > 1)
        {
            TryAddLike(posts[1].Id, librarianAccount.Id);
            TryAddLike(posts[1].Id, readerAccount.Id);
        }
        if (posts.Count > 2)
        {
            TryAddLike(posts[2].Id, adminAccount.Id);
            TryAddLike(posts[2].Id, librarianAccount.Id);
        }
        if (posts.Count > 3)
        {
            TryAddLike(posts[3].Id, librarianAccount.Id);
        }

        if (likes.Count > 0)
        {
            db.BlogPostLikes.AddRange(likes);
            await db.SaveChangesAsync();
        }
    }
}
