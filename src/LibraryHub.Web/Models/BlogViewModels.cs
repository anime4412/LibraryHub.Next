namespace LibraryHub.Web.Models;

public static class BlogTopics
{
    public static readonly IReadOnlyList<string> All =
    [
        "Review sách",
        "Thảo luận",
        "Gợi ý đọc",
        "Góc hỏi đáp",
        "Câu lạc bộ đọc"
    ];

    public static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "Thảo luận";
        var trimmed = raw.Trim();
        return All.FirstOrDefault(x => string.Equals(x, trimmed, StringComparison.OrdinalIgnoreCase)) ?? "Thảo luận";
    }
}

public sealed record BlogBookRef(
    int Id,
    string Title,
    string Author,
    string Category,
    string? CoverImagePath,
    int AvailableQuantity);

public sealed record BlogLikerView(
    Guid AccountId,
    string DisplayName,
    string RoleLabel,
    DateTimeOffset LikedAt,
    bool IsMe);

public sealed record BlogPostSummaryView(
    int Id,
    string Title,
    string Topic,
    string Excerpt,
    string AuthorDisplayName,
    string AuthorRoleLabel,
    string? ImageUrl,
    bool IsPinned,
    bool IsChatLocked,
    int ViewCount,
    int LikeCount,
    int MessageCount,
    bool IsLikedByMe,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastActivityAt,
    BlogBookRef? AttachedBook,
    string? LatestMessageAuthor,
    string? LatestMessagePreview);

public sealed record BlogIndexViewModel(
    IReadOnlyList<BlogPostSummaryView> Posts,
    IReadOnlyList<BlogPostSummaryView> LikedPosts,
    IReadOnlyList<BlogBookRef> CatalogBooks,
    string? SelectedTopic,
    string? SearchQuery,
    string Sort,
    bool OnlyLiked,
    int TotalPosts,
    int TotalMessages,
    bool IsAuthenticated);

public sealed record BlogChatMessageView(
    int Id,
    Guid SenderAccountId,
    string SenderDisplayName,
    string SenderRoleLabel,
    string Content,
    int? ReplyToMessageId,
    string? ReplyToAuthorName,
    string? ReplyToPreview,
    DateTimeOffset CreatedAt,
    bool CanDelete);

public sealed record BlogPostDetailViewModel(
    int Id,
    Guid AuthorAccountId,
    string AuthorDisplayName,
    string AuthorRoleLabel,
    string Topic,
    string Title,
    string Content,
    string? ImageUrl,
    bool IsPinned,
    bool IsChatLocked,
    int ViewCount,
    int LikeCount,
    int MessageCount,
    bool IsLikedByMe,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastActivityAt,
    BlogBookRef? AttachedBook,
    IReadOnlyList<BlogLikerView> RecentLikers,
    IReadOnlyList<BlogPostSummaryView> MyLikedPosts,
    IReadOnlyList<BlogBookRef> CatalogBooks,
    IReadOnlyList<BlogChatMessageView> Messages,
    IReadOnlyList<BlogPostSummaryView> RelatedPosts,
    bool IsAuthenticated,
    Guid? CurrentAccountId,
    bool IsModerator,
    bool CanManagePost,
    int OnlineCount);
