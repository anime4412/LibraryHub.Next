using System.Security.Claims;
using LibraryHub.Domain;
using LibraryHub.Infrastructure;
using LibraryHub.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Web.Controllers;

[AllowAnonymous]
public sealed class BlogController(LibraryDbContext db) : Controller
{
    [HttpGet("/blog")]
    public async Task<IActionResult> Index(
        string? topic = null,
        string? q = null,
        string? sort = "latest",
        bool liked = false,
        CancellationToken ct = default)
    {
        var currentAccountId = TryCurrentAccountId();
        var cleanTopic = string.IsNullOrWhiteSpace(topic) ? null : topic.Trim();
        var cleanQuery = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var cleanSort = string.Equals(sort, "popular", StringComparison.OrdinalIgnoreCase) ? "popular" : "latest";

        var allActivePosts = await db.BlogPosts
            .AsNoTracking()
            .Include(x => x.Book!)
                .ThenInclude(b => b.Author)
            .Include(x => x.Book!)
                .ThenInclude(b => b.Category)
            .Where(x => !x.IsDeleted)
            .ToListAsync(ct);

        var allActiveIds = allActivePosts.Select(x => x.Id).ToList();
        var messageCountMap = allActiveIds.Count == 0
            ? new Dictionary<int, int>()
            : await db.BlogChatMessages.AsNoTracking()
                .Where(x => !x.IsDeleted && allActiveIds.Contains(x.BlogPostId))
                .GroupBy(x => x.BlogPostId)
                .Select(g => new { PostId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.PostId, x => x.Count, ct);
        var likeCountMap = allActiveIds.Count == 0
            ? new Dictionary<int, int>()
            : await db.BlogPostLikes.AsNoTracking()
                .Where(x => allActiveIds.Contains(x.BlogPostId))
                .GroupBy(x => x.BlogPostId)
                .Select(g => new { PostId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.PostId, x => x.Count, ct);

        var totalPosts = allActivePosts.Count;
        var totalMessages = messageCountMap.Values.Sum();

        var likedOrderMap = currentAccountId.HasValue
            ? (await db.BlogPostLikes.AsNoTracking()
                .Where(l => l.AccountId == currentAccountId.Value)
                .OrderByDescending(l => l.Id)
                .Select(l => new { l.BlogPostId, l.Id, l.CreatedAt })
                .ToListAsync(ct))
                .GroupBy(x => x.BlogPostId)
                .ToDictionary(g => g.Key, g => g.First().Id)
            : new Dictionary<int, int>();

        var rawPosts = allActivePosts.AsEnumerable();
        if (liked)
        {
            rawPosts = currentAccountId.HasValue
                ? rawPosts.Where(p => likedOrderMap.ContainsKey(p.Id))
                : [];
        }
        if (cleanTopic is not null)
            rawPosts = rawPosts.Where(x => string.Equals(x.Topic, cleanTopic, StringComparison.OrdinalIgnoreCase));

        var filteredList = rawPosts.ToList();
        if (cleanQuery is not null)
        {
            var norm = SmartSearchHelper.Normalize(cleanQuery);
            filteredList = filteredList.Where(p =>
                SmartSearchHelper.Normalize(p.Title).Contains(norm, StringComparison.Ordinal)
                || SmartSearchHelper.Normalize(p.Content).Contains(norm, StringComparison.Ordinal)
                || SmartSearchHelper.Normalize(p.AuthorDisplayName).Contains(norm, StringComparison.Ordinal)
                || SmartSearchHelper.Normalize(p.Topic).Contains(norm, StringComparison.Ordinal)
                || (p.Book is not null && SmartSearchHelper.Normalize(p.Book.Title).Contains(norm, StringComparison.Ordinal)))
                .ToList();
        }

        var orderedPosts = liked
            ? filteredList.OrderByDescending(x => likedOrderMap.GetValueOrDefault(x.Id)).ThenByDescending(x => x.LastActivityAt).ToList()
            : cleanSort == "popular"
                ? filteredList.OrderByDescending(x => x.IsPinned).ThenByDescending(x => likeCountMap.GetValueOrDefault(x.Id)).ThenByDescending(x => messageCountMap.GetValueOrDefault(x.Id)).ThenByDescending(x => x.LastActivityAt).ToList()
                : filteredList.OrderByDescending(x => x.IsPinned).ThenByDescending(x => x.LastActivityAt).ThenByDescending(x => x.Id).ToList();

        var likedPostsEntities = currentAccountId.HasValue
            ? allActivePosts
                .Where(p => likedOrderMap.ContainsKey(p.Id))
                .OrderByDescending(p => likedOrderMap[p.Id])
                .ToList()
            : new List<BlogPost>();

        var neededPostIds = orderedPosts.Select(x => x.Id)
            .Concat(likedPostsEntities.Select(x => x.Id))
            .Distinct()
            .ToList();

        Dictionary<int, (string Author, string Preview)> latestMessages = neededPostIds.Count == 0
            ? new Dictionary<int, (string Author, string Preview)>()
            : (await db.BlogChatMessages.AsNoTracking()
                .Where(m => !m.IsDeleted && neededPostIds.Contains(m.BlogPostId))
                .OrderByDescending(m => m.Id)
                .Select(m => new { m.BlogPostId, m.SenderDisplayName, m.Content })
                .ToListAsync(ct))
                .GroupBy(m => m.BlogPostId)
                .ToDictionary(
                    g => g.Key,
                    g =>
                    {
                        var first = g.First();
                        return (Author: first.SenderDisplayName, Preview: TrimPreview(first.Content, 96));
                    });

        BlogPostSummaryView ToSummary(BlogPost p)
        {
            latestMessages.TryGetValue(p.Id, out var latest);
            return new BlogPostSummaryView(
                p.Id,
                p.Title,
                p.Topic,
                TrimPreview(p.Content, 190),
                p.AuthorDisplayName,
                p.AuthorRoleLabel,
                p.ImageUrl,
                p.IsPinned,
                p.IsChatLocked,
                p.ViewCount,
                likeCountMap.GetValueOrDefault(p.Id),
                messageCountMap.GetValueOrDefault(p.Id),
                likedOrderMap.ContainsKey(p.Id),
                p.CreatedAt,
                p.LastActivityAt,
                p.Book is null || p.Book.IsDeleted
                    ? null
                    : new BlogBookRef(
                        p.Book.Id,
                        p.Book.Title,
                        p.Book.Author?.Name ?? "Tác giả LibraryHub",
                        p.Book.Category?.Name ?? "Tổng hợp",
                        p.Book.CoverImagePath,
                        p.Book.AvailableQuantity),
                latest.Author,
                latest.Preview);
        }

        var summaries = orderedPosts.Select(ToSummary).ToList();
        var likedSummaries = likedPostsEntities.Select(ToSummary).ToList();

        var catalogBooks = await LoadCatalogBooksAsync(ct);

        return View(new BlogIndexViewModel(
            summaries,
            likedSummaries,
            catalogBooks,
            cleanTopic,
            cleanQuery,
            cleanSort,
            liked,
            totalPosts,
            totalMessages,
            currentAccountId.HasValue));
    }

    [HttpGet("/blog/{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct = default)
    {
        var post = await db.BlogPosts
            .Include(x => x.Book!)
                .ThenInclude(b => b.Author)
            .Include(x => x.Book!)
                .ThenInclude(b => b.Category)
            .SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);

        if (post is null) return NotFound();

        post.ViewCount += 1;
        await db.SaveChangesAsync(ct);

        var currentAccountId = TryCurrentAccountId();
        var isModerator = User.IsInRole("Staff") || User.IsInRole("Administrator");
        var canManagePost = isModerator || (currentAccountId.HasValue && post.AuthorAccountId == currentAccountId.Value);

        var recentLikersRaw = await (from l in db.BlogPostLikes.AsNoTracking()
                                     join u in db.Users.AsNoTracking() on l.AccountId equals u.Id
                                     where l.BlogPostId == id
                                     orderby l.Id descending
                                     select new
                                     {
                                         l.AccountId,
                                         u.DisplayName,
                                         u.AccountKind,
                                         l.CreatedAt
                                     })
                                     .Take(15)
                                     .ToListAsync(ct);

        var likerAccountIds = recentLikersRaw.Select(x => x.AccountId).Distinct().ToList();
        var readerNames = likerAccountIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.Readers.AsNoTracking()
                .Where(r => !r.IsDeleted && likerAccountIds.Contains(r.UserAccountId))
                .Select(r => new { r.UserAccountId, r.FullName })
                .ToDictionaryAsync(x => x.UserAccountId, x => x.FullName, ct);
        var staffNames = likerAccountIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await (from sa in db.StaffAccounts.AsNoTracking()
                     join e in db.Employees.AsNoTracking() on sa.EmployeeId equals e.Id
                     where !e.IsDeleted && likerAccountIds.Contains(sa.UserAccountId)
                     select new { sa.UserAccountId, e.FullName })
                .ToDictionaryAsync(x => x.UserAccountId, x => x.FullName, ct);

        string ResolveAccountDisplayName(Guid accId, string? fallback)
        {
            if (readerNames.TryGetValue(accId, out var rName) && !string.IsNullOrWhiteSpace(rName))
                return rName.Trim();
            if (staffNames.TryGetValue(accId, out var sName) && !string.IsNullOrWhiteSpace(sName))
                return sName.Trim();
            return string.IsNullOrWhiteSpace(fallback) ? "Thành viên LibraryHub" : fallback.Trim();
        }

        var recentLikers = recentLikersRaw
            .Select(x => new BlogLikerView(
                x.AccountId,
                ResolveAccountDisplayName(x.AccountId, x.DisplayName),
                RoleLabelFor(x.AccountKind),
                x.CreatedAt,
                currentAccountId.HasValue && x.AccountId == currentAccountId.Value))
            .OrderByDescending(x => x.IsMe)
            .ThenByDescending(x => x.LikedAt)
            .ToList();

        var actualLikeCount = await db.BlogPostLikes.AsNoTracking().CountAsync(l => l.BlogPostId == id, ct);
        var actualMessageCount = await db.BlogChatMessages.AsNoTracking().CountAsync(m => m.BlogPostId == id && !m.IsDeleted, ct);
        if (post.LikeCount != actualLikeCount || post.MessageCount != actualMessageCount)
        {
            post.LikeCount = actualLikeCount;
            post.MessageCount = actualMessageCount;
            await db.SaveChangesAsync(ct);
        }

        var isLikedByMe = recentLikers.Any(x => x.IsMe)
            || (currentAccountId.HasValue && await db.BlogPostLikes.AsNoTracking()
                .AnyAsync(l => l.BlogPostId == id && l.AccountId == currentAccountId.Value, ct));

        var myLikedPosts = currentAccountId.HasValue
            ? await (from l in db.BlogPostLikes.AsNoTracking()
                     join p in db.BlogPosts.AsNoTracking() on l.BlogPostId equals p.Id
                     where l.AccountId == currentAccountId.Value && !p.IsDeleted
                     orderby l.Id descending
                     select new BlogPostSummaryView(
                         p.Id,
                         p.Title,
                         p.Topic,
                         "",
                         p.AuthorDisplayName,
                         p.AuthorRoleLabel,
                         p.ImageUrl,
                         p.IsPinned,
                         p.IsChatLocked,
                         p.ViewCount,
                         p.LikeCount,
                         p.MessageCount,
                         true,
                         p.CreatedAt,
                         p.LastActivityAt,
                         null,
                         null,
                         null))
                     .Take(12)
                     .ToListAsync(ct)
            : new List<BlogPostSummaryView>();

        var rawMessages = await db.BlogChatMessages.AsNoTracking()
            .Where(m => m.BlogPostId == id && !m.IsDeleted)
            .OrderByDescending(m => m.Id)
            .Take(250)
            .ToListAsync(ct);
        rawMessages.Reverse();

        var messages = rawMessages.Select(m => new BlogChatMessageView(
            m.Id,
            m.SenderAccountId,
            m.SenderDisplayName,
            m.SenderRoleLabel,
            m.Content,
            m.ReplyToMessageId,
            m.ReplyToAuthorName,
            m.ReplyToPreview,
            m.CreatedAt,
            canManagePost || (currentAccountId.HasValue && m.SenderAccountId == currentAccountId.Value)))
            .ToList();

        var relatedRaw = await db.BlogPosts.AsNoTracking()
            .Where(x => !x.IsDeleted && x.Id != id)
            .OrderByDescending(x => x.IsPinned)
            .ThenByDescending(x => x.LastActivityAt)
            .Take(4)
            .ToListAsync(ct);

        var related = relatedRaw.Select(p => new BlogPostSummaryView(
            p.Id,
            p.Title,
            p.Topic,
            TrimPreview(p.Content, 110),
            p.AuthorDisplayName,
            p.AuthorRoleLabel,
            p.ImageUrl,
            p.IsPinned,
            p.IsChatLocked,
            p.ViewCount,
            p.LikeCount,
            p.MessageCount,
            false,
            p.CreatedAt,
            p.LastActivityAt,
            null,
            null,
            null)).ToList();

        var attachedBook = post.Book is null || post.Book.IsDeleted
            ? null
            : new BlogBookRef(
                post.Book.Id,
                post.Book.Title,
                post.Book.Author?.Name ?? "Tác giả LibraryHub",
                post.Book.Category?.Name ?? "Tổng hợp",
                post.Book.CoverImagePath,
                post.Book.AvailableQuantity);

        var catalogBooks = canManagePost ? await LoadCatalogBooksAsync(ct) : [];

        return View(new BlogPostDetailViewModel(
            post.Id,
            post.AuthorAccountId,
            post.AuthorDisplayName,
            post.AuthorRoleLabel,
            post.Topic,
            post.Title,
            post.Content,
            post.ImageUrl,
            post.IsPinned,
            post.IsChatLocked,
            post.ViewCount,
            post.LikeCount,
            post.MessageCount,
            isLikedByMe,
            post.CreatedAt,
            post.LastActivityAt,
            attachedBook,
            recentLikers,
            myLikedPosts,
            catalogBooks,
            messages,
            related,
            currentAccountId.HasValue,
            currentAccountId,
            isModerator,
            canManagePost,
            BlogHub.GetOnlineCount(post.Id)));
    }

    private Task<List<BlogBookRef>> LoadCatalogBooksAsync(CancellationToken ct) =>
        db.Books.AsNoTracking()
            .Include(b => b.Author)
            .Include(b => b.Category)
            .Where(b => !b.IsDeleted)
            .OrderBy(b => b.Title)
            .Select(b => new BlogBookRef(
                b.Id,
                b.Title,
                b.Author != null ? b.Author.Name : "LibraryHub",
                b.Category != null ? b.Category.Name : "Tổng hợp",
                b.CoverImagePath,
                b.AvailableQuantity))
            .ToListAsync(ct);

    private Guid? TryCurrentAccountId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static string RoleLabelFor(AccountKind kind) => kind switch
    {
        AccountKind.Administrator => "Quản trị viên",
        AccountKind.Internal => "Thủ thư",
        _ => "Độc giả"
    };

    private static string TrimPreview(string value, int maxLen)
    {
        var single = value.Replace("\r", " ").Replace("\n", " ").Trim();
        return single.Length <= maxLen ? single : single[..(maxLen - 1)].TrimEnd() + "…";
    }
}
