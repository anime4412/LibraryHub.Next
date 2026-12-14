using System.Security.Claims;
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
        CancellationToken ct = default)
    {
        var currentAccountId = TryCurrentAccountId();
        var cleanTopic = string.IsNullOrWhiteSpace(topic) ? null : topic.Trim();
        var cleanQuery = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var cleanSort = string.Equals(sort, "popular", StringComparison.OrdinalIgnoreCase) ? "popular" : "latest";

        var baseQuery = db.BlogPosts
            .AsNoTracking()
            .Include(x => x.Book!)
                .ThenInclude(b => b.Author)
            .Include(x => x.Book!)
                .ThenInclude(b => b.Category)
            .Where(x => !x.IsDeleted);

        var totalPosts = await baseQuery.CountAsync(ct);
        var totalMessages = await db.BlogChatMessages.AsNoTracking().CountAsync(x => !x.IsDeleted, ct);

        if (cleanTopic is not null)
            baseQuery = baseQuery.Where(x => x.Topic == cleanTopic);

        var rawPosts = await baseQuery.ToListAsync(ct);
        if (cleanQuery is not null)
        {
            var norm = SmartSearchHelper.Normalize(cleanQuery);
            rawPosts = rawPosts.Where(p =>
                SmartSearchHelper.Normalize(p.Title).Contains(norm, StringComparison.Ordinal)
                || SmartSearchHelper.Normalize(p.Content).Contains(norm, StringComparison.Ordinal)
                || SmartSearchHelper.Normalize(p.AuthorDisplayName).Contains(norm, StringComparison.Ordinal)
                || SmartSearchHelper.Normalize(p.Topic).Contains(norm, StringComparison.Ordinal)
                || (p.Book is not null && SmartSearchHelper.Normalize(p.Book.Title).Contains(norm, StringComparison.Ordinal)))
                .ToList();
        }

        var orderedPosts = cleanSort == "popular"
            ? rawPosts.OrderByDescending(x => x.IsPinned).ThenByDescending(x => x.LikeCount).ThenByDescending(x => x.MessageCount).ThenByDescending(x => x.LastActivityAt).ToList()
            : rawPosts.OrderByDescending(x => x.IsPinned).ThenByDescending(x => x.LastActivityAt).ThenByDescending(x => x.Id).ToList();

        var postIds = orderedPosts.Select(x => x.Id).ToList();

        Dictionary<int, (string Author, string Preview)> latestMessages = postIds.Count == 0
            ? new Dictionary<int, (string Author, string Preview)>()
            : (await db.BlogChatMessages.AsNoTracking()
                .Where(m => !m.IsDeleted && postIds.Contains(m.BlogPostId))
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

        var likedSet = currentAccountId.HasValue && postIds.Count > 0
            ? (await db.BlogPostLikes.AsNoTracking()
                .Where(l => l.AccountId == currentAccountId.Value && postIds.Contains(l.BlogPostId))
                .Select(l => l.BlogPostId)
                .ToListAsync(ct))
                .ToHashSet()
            : new HashSet<int>();

        var summaries = orderedPosts.Select(p =>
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
                p.LikeCount,
                p.MessageCount,
                likedSet.Contains(p.Id),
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
        }).ToList();

        var catalogBooks = await db.Books.AsNoTracking()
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

        return View(new BlogIndexViewModel(
            summaries,
            catalogBooks,
            cleanTopic,
            cleanQuery,
            cleanSort,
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

        var isLikedByMe = currentAccountId.HasValue && await db.BlogPostLikes.AsNoTracking()
            .AnyAsync(l => l.BlogPostId == id && l.AccountId == currentAccountId.Value, ct);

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
            messages,
            related,
            currentAccountId.HasValue,
            currentAccountId,
            isModerator,
            canManagePost,
            BlogHub.GetOnlineCount(post.Id)));
    }

    private Guid? TryCurrentAccountId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static string TrimPreview(string value, int maxLen)
    {
        var single = value.Replace("\r", " ").Replace("\n", " ").Trim();
        return single.Length <= maxLen ? single : single[..(maxLen - 1)].TrimEnd() + "…";
    }
}
