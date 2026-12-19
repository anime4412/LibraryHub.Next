using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using LibraryHub.Application;
using LibraryHub.Domain;
using LibraryHub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Web;

public sealed record ChatTurn(string Role, string Text);

public sealed record ChatbotBookCard(
    int Id,
    string Title,
    string Author,
    string Category,
    int AvailableQuantity,
    string? CoverImagePath);

public sealed record AiChatbotReply(
    string Answer,
    IReadOnlyList<string> SuggestedActions,
    IReadOnlyList<ChatbotBookCard> Books,
    bool PoweredByAi,
    IReadOnlyList<string>? FollowUps = null,
    bool IsError = false,
    bool Retryable = false);

public sealed record AiChatStreamEvent(
    string Type,
    string? Text = null,
    AiChatbotReply? Reply = null);

public sealed record CatalogQueryAnalysis(
    IReadOnlyList<ChatbotBookCard> MatchedBooks,
    bool IsStrictConstraint,
    bool IsBookDiscoveryQuery,
    int RequestedLimit,
    string? ConstraintSummary);

public sealed partial class GeminiChatbotService(
    LibraryDbContext db,
    CatalogReadCache catalogCache,
    IHttpClientFactory httpFactory,
    IConfiguration configuration,
    ILogger<GeminiChatbotService> logger)
{
    private const string FollowUpMarkerPrefix = "[FOLLOWUPS";
    private const int StreamHoldbackLength = 36;
    private const int MaxCatalogBooksInPrompt = 120;
    private static readonly int[] RetryDelaysMs = [600, 1400];

    private static readonly HashSet<string> VietnameseChatStopwords = new(StringComparer.Ordinal)
    {
        "toi", "minh", "em", "anh", "chi", "ban", "ad", "admin", "bot", "ai", "oi", "a", "nha", "nhe", "nhi", "ha",
        "tim", "kiem", "goi", "y", "de", "xuat", "cho", "hoi", "xem", "xin", "giup", "voi", "biet", "ke", "ten",
        "liet", "doc", "cuon", "quyen", "dau", "sach", "tac", "pham", "bai", "viet", "loai", "the", "chu", "cai",
        "ky", "tu", "bat", "dau", "bang", "van", "la", "cua", "co", "khong", "nhung", "cac", "nao", "may", "bao",
        "nhieu", "ve", "trong", "thu", "vien", "duoc", "bi", "mat", "hu", "hong", "rach", "tre", "han", "qua",
        "den", "bu", "phat", "tien", "nop", "thanh", "toan", "chuyen", "khoan", "vietqr", "gia", "dat", "truoc",
        "muon", "tra", "phieu", "gio", "uy", "tin", "diem", "dang", "nhap", "tai", "khoan", "khau", "ho", "tro",
        "nhan", "giao", "sao", "nhu", "nay", "kia", "do", "day", "va", "hoac", "hay", "nhat", "nua", "them",
        "di", "ra", "vao", "len", "xuong", "chi", "tiet", "quy", "dinh", "chinh", "coi", "cach", "huong", "dan",
        "blog", "phong", "chat", "thao", "luan", "thich", "so", "luong", "tat", "ca", "toan", "bo", "duoi",
        "tren", "nho", "lon", "khac", "tuong", "cam", "on", "chao", "hi", "hello", "mot", "hai", "ba", "bon",
        "nam", "sau", "bay", "tam", "chin", "muoi", "vai", "it", "top", "hot", "noi", "san", "het",
        "thi", "vay", "neu", "ma", "boi", "vi", "khi", "luc", "can", "phai", "nen", "gi", "lau", "roi",
        "chua", "da", "se", "cung", "rat", "lam", "nhanh", "xong", "du", "thieu", "moi", "con", "the", "nao"
    };

    private static readonly (string[] Triggers, string[] Targets)[] TopicSynonyms =
    [
        (["lap trinh", "code", "phan mem", "cntt", "cong nghe", "may tinh", "thuat toan", "hacker", "bao mat", "an toan thong tin", "python", "it"], ["toan", "khoa hoc may tinh", "python", "hacker", "code", "algorithm", "discrete"]),
        (["toan hoc", "toan roi rac", "logic", "dai so", "do thi"], ["toan", "khoa hoc may tinh", "discrete mathematics"]),
        (["sinh hoc", "di truyen", "te bao", "y sinh"], ["sinh hoc", "biology"]),
        (["chua lanh", "tam ly", "stress", "met moi", "buon", "lo au", "ap luc", "tinh than", "suy nghi", "binh an"], ["tam ly", "self", "gentle reminder", "mountain is you", "when you re ready", "believe everything"]),
        (["phat trien ban than", "thoi quen", "ky luat", "thanh cong", "nang suat", "hieu qua", "tap trung", "tri hoan", "tiem thuc"], ["phat trien ban than", "atomic habits", "eat that frog", "12 rules", "subconscious"]),
        (["vien tuong", "sci fi", "scifi", "vu tru", "khong gian", "tuong lai", "hanh tinh", "robot", "nguoi may"], ["khoa hoc vien tuong", "luu tu han", "asimov", "foundation", "dark forest", "death s end", "space odyssey", "difference engine", "hyperion", "roadside picnic", "player of games"]),
        (["kinh dien", "co dien", "van hoc", "trinh tham", "giat gan", "bi an"], ["van hoc", "kinh dien", "trinh tham", "silent patient", "frankenstein", "dorian gray"]),
        (["tinh cam", "lang man", "yeu duong", "gia tuong", "thieu nhi", "thieu nien", "ya"], ["lang man", "gia tuong", "ends with us", "summer i turned pretty", "cruel prince", "shatter me", "wimpy kid"])
    ];

    [GeneratedRegex(@"/books/(\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex BookLinkPattern();

    [GeneratedRegex(@"\[ID\s*:\s*(\d+)\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BracketIdPattern();

    [GeneratedRegex(@"\[FOLLOWU?P?S?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FollowUpPrefixPattern();

    [GeneratedRegex(@"\s*\[FOLLOWU?P?S?\s*:\s*([^\r\n\]]*)\]?\s*$", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex FollowUpBlockPattern();

    [GeneratedRegex(@"`(\[[^\]`\r\n]+\]\(/[^)`\r\n]+\))`", RegexOptions.CultureInvariant)]
    private static partial Regex BacktickedMarkdownLinkPattern();

    [GeneratedRegex(@"`(/[a-zA-Z0-9\-_/#?=&.%]+)`", RegexOptions.CultureInvariant)]
    private static partial Regex BacktickedRoutePattern();

    [GeneratedRegex(@"(?:chu(?:\s+cai)?\s+dau(?:\s+tien)?(?:\s+la)?(?:\s+chu)?|bat\s+dau(?:\s+(?:bang|voi))?(?:\s+chu(?:\s+cai)?)?|ky\s+tu\s+dau(?:\s+tien)?(?:\s+la)?(?:\s+chu)?|(?:ten|tua)(?:\s+sach)?\s+(?:bat\s+dau(?:\s+bang)?|co\s+chu\s+dau(?:\s+la)?)|mo\s+dau\s+(?:bang|voi)(?:\s+chu)?|van)\s+([a-z0-9])\b", RegexOptions.CultureInvariant)]
    private static partial Regex StartsWithLetterPattern();

    [GeneratedRegex(@"(?<!\d)(\d{1,2})\s*(?:cuon|quyen|dau\s+sach|tac\s+pham|sach)\b", RegexOptions.CultureInvariant)]
    private static partial Regex RequestedCountPattern();

    public async Task<AiChatbotReply> ReplyAsync(
        string question,
        IReadOnlyList<ChatTurn>? history,
        int? readerId,
        CancellationToken ct,
        int? currentBookId = null)
    {
        var cleanQuestion = (question ?? string.Empty).Trim();
        var snapshot = await catalogCache.GetSnapshotAsync(db, ct);
        var queryAnalysis = AnalyzeCatalogQuery(snapshot.ShelfBooks, snapshot.Categories, cleanQuestion);
        var currentBook = currentBookId is > 0
            ? snapshot.ShelfBooks.FirstOrDefault(x => x.Id == currentBookId.Value)
            : null;
        var readerSummary = await BuildReaderSummaryAsync(readerId, ct);

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
            return BuildAiUnavailableReply(readerId.HasValue);

        var systemPrompt = BuildSystemInstruction(snapshot.Settings, readerSummary, snapshot, queryAnalysis, currentBook);
        var payload = BuildRequestPayload(systemPrompt, cleanQuestion, history);

        foreach (var model in ResolveCandidateModels())
        {
            var result = await TryCallGeminiWithRetryAsync(apiKey, model, payload, ct);
            if (result is null || string.IsNullOrWhiteSpace(result.Text))
                continue;

            var reply = BuildSuccessReply(result.Text, cleanQuestion, snapshot.ShelfBooks, queryAnalysis, currentBook, readerId.HasValue);
            if (IsSuspiciouslyTruncated(reply.Answer, result.FinishReason, queryAnalysis))
                continue;
            return reply;
        }

        return BuildAiUnavailableReply(readerId.HasValue);
    }

    public async IAsyncEnumerable<AiChatStreamEvent> StreamReplyAsync(
        string question,
        IReadOnlyList<ChatTurn>? history,
        int? readerId,
        [EnumeratorCancellation] CancellationToken ct,
        int? currentBookId = null)
    {
        var cleanQuestion = (question ?? string.Empty).Trim();
        var snapshot = await catalogCache.GetSnapshotAsync(db, ct);
        var queryAnalysis = AnalyzeCatalogQuery(snapshot.ShelfBooks, snapshot.Categories, cleanQuestion);
        var currentBook = currentBookId is > 0
            ? snapshot.ShelfBooks.FirstOrDefault(x => x.Id == currentBookId.Value)
            : null;
        var readerSummary = await BuildReaderSummaryAsync(readerId, ct);

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            yield return new AiChatStreamEvent("error", Reply: BuildAiUnavailableReply(readerId.HasValue));
            yield break;
        }

        var systemPrompt = BuildSystemInstruction(snapshot.Settings, readerSummary, snapshot, queryAnalysis, currentBook);
        var payload = BuildRequestPayload(systemPrompt, cleanQuestion, history);

        var completed = false;
        var emittedLength = 0;
        var suppressStreamingDeltas = false;
        var finalRawAnswer = string.Empty;

        foreach (var model in ResolveCandidateModels())
        {
            for (var attempt = 0; attempt < 2; attempt++)
            {
                if (attempt > 0)
                    await Task.Delay(RetryDelaysMs[attempt - 1], ct);

                var outcome = await OpenGeminiStreamAsync(apiKey, model, payload, ct);
                if (outcome.Response is null)
                {
                    if (!outcome.ShouldRetry)
                        break;
                    continue;
                }

                var attemptBuilder = new StringBuilder();
                var streamInterrupted = false;
                string? finishReason = null;

                using (var response = outcome.Response)
                await using (var stream = await response.Content.ReadAsStreamAsync(ct))
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    while (!ct.IsCancellationRequested)
                    {
                        string? line;
                        try
                        {
                            line = await reader.ReadLineAsync(ct);
                        }
                        catch (Exception ex) when (!ct.IsCancellationRequested && (ex is IOException or HttpRequestException or TaskCanceledException))
                        {
                            logger.LogWarning("Gemini SSE stream interrupted on model {Model} attempt {Attempt} ({ExceptionType}).", model, attempt + 1, ex.GetType().Name);
                            streamInterrupted = true;
                            break;
                        }

                        if (line is null)
                            break;
                        if (!line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                            continue;

                        var data = line[5..].Trim();
                        if (string.IsNullOrWhiteSpace(data) || string.Equals(data, "[DONE]", StringComparison.Ordinal))
                            continue;

                        var (chunk, chunkFinishReason) = ExtractChunkFromGeminiPayload(data);
                        if (!string.IsNullOrWhiteSpace(chunkFinishReason))
                            finishReason = chunkFinishReason;
                        if (string.IsNullOrEmpty(chunk))
                            continue;

                        attemptBuilder.Append(chunk);
                        if (suppressStreamingDeltas)
                            continue;

                        var currentFull = attemptBuilder.ToString();
                        var markerMatch = FollowUpPrefixPattern().Match(currentFull, emittedLength);
                        if (markerMatch.Success && markerMatch.Value.Length >= 8)
                        {
                            var markerIdx = markerMatch.Index;
                            if (markerIdx > emittedLength && emittedLength > 0)
                            {
                                var tailBeforeMarker = currentFull[emittedLength..markerIdx].TrimEnd();
                                if (tailBeforeMarker.Length > 0)
                                    yield return new AiChatStreamEvent("delta", Text: tailBeforeMarker);
                                emittedLength = markerIdx;
                            }
                            suppressStreamingDeltas = true;
                            continue;
                        }

                        var safeEnd = currentFull.Length - StreamHoldbackLength;
                        if (safeEnd > emittedLength)
                        {
                            var safeSlice = currentFull[emittedLength..safeEnd];
                            emittedLength = safeEnd;
                            yield return new AiChatStreamEvent("delta", Text: safeSlice);
                        }
                    }
                }

                var rawAttempt = attemptBuilder.ToString();
                var (candidateClean, _) = ExtractAnswerAndFollowUps(rawAttempt);
                var truncatedOrIncomplete = streamInterrupted
                    || IsSuspiciouslyTruncated(candidateClean, finishReason, queryAnalysis);

                if (!string.IsNullOrWhiteSpace(candidateClean) && !truncatedOrIncomplete)
                {
                    finalRawAnswer = rawAttempt;
                    completed = true;
                    break;
                }

                if (truncatedOrIncomplete)
                {
                    logger.LogWarning(
                        "Gemini stream response looked truncated on model {Model} (len={Len}, emitted={Emitted}, finishReason={Reason}, interrupted={Interrupted}); trying next attempt/model.",
                        model, candidateClean.Length, emittedLength, finishReason ?? "none", streamInterrupted);
                    if (string.IsNullOrWhiteSpace(finalRawAnswer) || candidateClean.Length > ExtractAnswerAndFollowUps(finalRawAnswer).CleanAnswer.Length)
                        finalRawAnswer = rawAttempt;
                    suppressStreamingDeltas = true;
                    continue;
                }

                if (emittedLength == 0)
                    suppressStreamingDeltas = false;

                if (!streamInterrupted && string.IsNullOrWhiteSpace(candidateClean))
                    continue;
            }

            if (completed)
                break;
        }

        if (!completed)
        {
            // Last-chance non-streaming attempt before surfacing error
            foreach (var model in ResolveCandidateModels())
            {
                var fallbackResult = await TryCallGeminiWithRetryAsync(apiKey, model, payload, ct);
                if (fallbackResult is not null && !string.IsNullOrWhiteSpace(fallbackResult.Text))
                {
                    var (fallbackClean, _) = ExtractAnswerAndFollowUps(fallbackResult.Text);
                    if (!IsSuspiciouslyTruncated(fallbackClean, fallbackResult.FinishReason, queryAnalysis))
                    {
                        finalRawAnswer = fallbackResult.Text;
                        completed = true;
                        break;
                    }
                }
            }
        }

        if (!completed)
        {
            if (ExtractAnswerAndFollowUps(finalRawAnswer).CleanAnswer.Length >= 80)
            {
                completed = true;
            }
            else
            {
                yield return new AiChatStreamEvent("error", Reply: BuildAiUnavailableReply(readerId.HasValue));
                yield break;
            }
        }

        var (cleanAnswer, followUps) = ExtractAnswerAndFollowUps(finalRawAnswer);
        if (!suppressStreamingDeltas && cleanAnswer.Length > emittedLength)
        {
            var finalDelta = cleanAnswer[emittedLength..];
            if (finalDelta.Length > 0)
                yield return new AiChatStreamEvent("delta", Text: finalDelta);
        }

        var reply = BuildSuccessReply(cleanAnswer, followUps, cleanQuestion, snapshot.ShelfBooks, queryAnalysis, currentBook, readerId.HasValue);
        yield return new AiChatStreamEvent("done", Reply: reply);
    }

    private static bool IsSuspiciouslyTruncated(string cleanAnswer, string? finishReason, CatalogQueryAnalysis analysis)
    {
        var trimmed = (cleanAnswer ?? string.Empty).Trim();
        if (trimmed.Length == 0)
            return true;

        if (string.Equals(finishReason, "MAX_TOKENS", StringComparison.OrdinalIgnoreCase))
            return true;

        if (trimmed.Length < 18 && !string.Equals(finishReason, "STOP", StringComparison.OrdinalIgnoreCase))
            return true;

        if ((analysis.IsBookDiscoveryQuery || analysis.IsStrictConstraint) && trimmed.Length < 25)
            return true;

        // Guard against mid-sentence truncation where Gemini ends right after a dangling intro word/colon.
        var lastChar = trimmed[^1];
        if (lastChar is ':' or ',' or ';' or '-' && trimmed.Length < 140)
            return true;
        if (trimmed.Length < 120
            && (trimmed.EndsWith(" về", StringComparison.OrdinalIgnoreCase)
                || trimmed.EndsWith(" là", StringComparison.OrdinalIgnoreCase)
                || trimmed.EndsWith(" gồm", StringComparison.OrdinalIgnoreCase)
                || trimmed.EndsWith(" như sau", StringComparison.OrdinalIgnoreCase)
                || trimmed.EndsWith(" và", StringComparison.OrdinalIgnoreCase)))
            return true;

        return false;
    }

    public static (string CleanAnswer, IReadOnlyList<string> FollowUps) ExtractAnswerAndFollowUps(string rawText)
    {
        var text = (rawText ?? string.Empty).Trim();
        if (text.Length == 0)
            return (string.Empty, []);

        var match = FollowUpBlockPattern().Match(text);
        if (!match.Success)
        {
            var prefixIdx = text.LastIndexOf("[FOLLOW", StringComparison.OrdinalIgnoreCase);
            if (prefixIdx >= 0)
            {
                var before = text[..prefixIdx].TrimEnd();
                var rawList = text[prefixIdx..];
                var colonIdx = rawList.IndexOf(':');
                var items = colonIdx >= 0
                    ? ParseFollowUpItems(rawList[(colonIdx + 1)..].TrimEnd(']', ' ', '\r', '\n'))
                    : [];
                return (before, items);
            }
            return (text, []);
        }

        var clean = text[..match.Index].TrimEnd();
        var followUps = ParseFollowUpItems(match.Groups[1].Value);
        return (clean, followUps);
    }

    public async Task<string?> BuildReaderSummaryAsync(int? readerId, CancellationToken ct)
    {
        if (!readerId.HasValue) return null;

        var reader = await db.Readers.AsNoTracking()
            .Where(x => x.Id == readerId.Value && !x.IsDeleted)
            .Select(x => new
            {
                x.Id,
                x.FullName,
                x.ReaderCode,
                x.MaxBorrowBooks,
                x.ExpiresOn,
                x.ConsecutiveLoginDays
            })
            .SingleOrDefaultAsync(ct);
        if (reader is null) return null;

        var activeSlips = await db.BorrowSlips.AsNoTracking()
            .Where(x => x.ReaderId == reader.Id
                && (x.Status == BorrowStatus.PendingApproval
                    || x.Status == BorrowStatus.ApprovedAwaitingPickup
                    || x.Status == BorrowStatus.Borrowing
                    || x.Status == BorrowStatus.Overdue
                    || x.Status == BorrowStatus.PendingExtension))
            .OrderByDescending(x => x.RequestedAt)
            .Select(x => new
            {
                x.Code,
                x.Status,
                x.DueAt,
                Details = x.Details.Select(d => new
                {
                    Title = d.Book != null ? d.Book.Title : $"Sách #{d.BookId}",
                    Remaining = d.Quantity - d.ReturnedQuantity,
                    d.DueAt
                }).ToList()
            })
            .Take(6)
            .ToListAsync(ct);

        var overdueCount = activeSlips.Count(x => x.Status == BorrowStatus.Overdue);

        var unpaidFineItems = await db.Fines.AsNoTracking()
            .Where(x => x.ReaderId == reader.Id
                && (x.Status == FineStatus.Unpaid || x.Status == FineStatus.PartiallyPaid))
            .Select(x => new
            {
                x.Code,
                x.Type,
                Remaining = x.Amount - x.PaidAmount,
                x.Reason
            })
            .ToListAsync(ct);
        var unpaidTotal = unpaidFineItems.Sum(x => x.Remaining);

        var activeReservations = await (
            from r in db.Reservations.AsNoTracking()
            join b in db.Books.AsNoTracking() on r.BookId equals b.Id
            where r.ReaderId == reader.Id
                && (r.Status == ReservationStatus.Waiting
                    || r.Status == ReservationStatus.ReadyToBorrow
                    || r.Status == ReservationStatus.Approved)
            orderby r.ReservedAt descending
            select new { b.Title, r.Status, r.ExpiresAt })
            .Take(5)
            .ToListAsync(ct);

        var favoriteTitles = await (
            from f in db.BookFavorites.AsNoTracking()
            join b in db.Books.AsNoTracking() on f.BookId equals b.Id
            where f.ReaderId == reader.Id && !b.IsDeleted
            orderby f.CreatedAt descending
            select b.Title)
            .Take(6)
            .ToListAsync(ct);

        var reputationScore = Math.Clamp(
            90 + reader.ConsecutiveLoginDays * 2 - overdueCount * 15 - (unpaidTotal > 0 ? 15 : 0),
            20,
            100);

        var sb = new StringBuilder();
        sb.AppendLine($"HỒ SƠ ĐỘC GIẢ ĐANG ĐĂNG NHẬP: {reader.FullName} (Mã thẻ: {reader.ReaderCode})");
        sb.AppendLine($"- Hiệu lực thẻ: {reader.ExpiresOn:dd/MM/yyyy} | Hạn mức mượn tối đa: {reader.MaxBorrowBooks} cuốn | Chuỗi đọc liên tiếp: {reader.ConsecutiveLoginDays} ngày");
        sb.AppendLine($"- Điểm uy tín hiện tại: {reputationScore}/100 (công thức: 90 + 2×chuỗi ngày - 15×phiếu quá hạn - 15 nếu còn nợ phạt, giới hạn 20–100)");

        if (activeSlips.Count == 0)
        {
            sb.AppendLine("- Phiếu mượn đang mở: Không có.");
        }
        else
        {
            sb.AppendLine($"- Phiếu mượn đang mở ({activeSlips.Count} phiếu, quá hạn {overdueCount}):");
            foreach (var slip in activeSlips)
            {
                var booksText = string.Join(", ", slip.Details.Select(d => $"{d.Title} (x{Math.Max(1, d.Remaining)})"));
                var due = slip.Details.Select(d => d.DueAt).FirstOrDefault(d => d.HasValue) ?? slip.DueAt;
                var dueText = due.HasValue ? $" | Hạn trả: {due.Value.ToLocalTime():dd/MM/yyyy}" : string.Empty;
                sb.AppendLine($"  * {slip.Code} [{slip.Status.ToVietnamese()}]{dueText}: {booksText}");
            }
        }

        if (unpaidFineItems.Count == 0)
        {
            sb.AppendLine("- Tiền phạt chưa thanh toán: 0đ (hồ sơ sạch).");
        }
        else
        {
            sb.AppendLine($"- Tiền phạt chưa thanh toán ({unpaidFineItems.Count} khoản, tổng {unpaidTotal:N0}đ):");
            foreach (var fine in unpaidFineItems.Take(4))
                sb.AppendLine($"  * {fine.Code} ({fine.Type.ToVietnamese()}): còn {fine.Remaining:N0}đ — {fine.Reason ?? "Phí phạt thư viện"}");
        }

        if (activeReservations.Count > 0)
        {
            sb.AppendLine("- Sách đang đặt trước:");
            foreach (var res in activeReservations)
                sb.AppendLine($"  * {res.Title} [{res.Status.ToVietnamese()}]");
        }

        if (favoriteTitles.Count > 0)
            sb.AppendLine($"- Sách yêu thích gần đây: {string.Join(", ", favoriteTitles)}.");

        return sb.ToString();
    }

    private IEnumerable<string> ResolveCandidateModels()
    {
        var primaryModel = configuration["Gemini:Model"];
        if (string.IsNullOrWhiteSpace(primaryModel))
            primaryModel = "gemini-flash-lite-latest";

        return new[] { primaryModel, "gemini-flash-latest", "gemini-flash-lite-latest" }
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private string? ResolveApiKey()
    {
        var key = configuration["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(key))
            key = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            key = Environment.GetEnvironmentVariable("Gemini__ApiKey");
        return string.IsNullOrWhiteSpace(key) ? null : key.Trim();
    }

    private AiChatbotReply BuildSuccessReply(
        string rawAnswer,
        string question,
        IReadOnlyList<IndexedBookSearchEntry> allBooks,
        CatalogQueryAnalysis queryAnalysis,
        IndexedBookSearchEntry? currentBook,
        bool isReaderAuthenticated)
    {
        var (cleanAnswer, followUps) = ExtractAnswerAndFollowUps(rawAnswer);
        return BuildSuccessReply(cleanAnswer, followUps, question, allBooks, queryAnalysis, currentBook, isReaderAuthenticated);
    }

    private AiChatbotReply BuildSuccessReply(
        string cleanAnswer,
        IReadOnlyList<string> followUps,
        string question,
        IReadOnlyList<IndexedBookSearchEntry> allBooks,
        CatalogQueryAnalysis queryAnalysis,
        IndexedBookSearchEntry? currentBook,
        bool isReaderAuthenticated)
    {
        var byId = allBooks.ToDictionary(x => x.Id);
        var sanitizedAnswer = SanitizeAnswerBookTags(cleanAnswer, byId);
        var maxCards = Math.Clamp(queryAnalysis.RequestedLimit, 4, 8);
        var cards = ResolveReplyCards(sanitizedAnswer, allBooks, currentBook, question, maxCards);
        var actions = BuildSuggestedActions(question, cards, isReaderAuthenticated);
        return new AiChatbotReply(sanitizedAnswer, actions, cards, PoweredByAi: true, FollowUps: followUps);
    }

    private static string SanitizeAnswerBookTags(string answer, IReadOnlyDictionary<int, IndexedBookSearchEntry> byId)
    {
        if (string.IsNullOrWhiteSpace(answer))
            return string.Empty;

        var cleaned = BacktickedMarkdownLinkPattern().Replace(answer, "$1");
        cleaned = BacktickedRoutePattern().Replace(cleaned, "$1");

        return BracketIdPattern().Replace(cleaned, match =>
        {
            if (int.TryParse(match.Groups[1].Value, out var id) && byId.TryGetValue(id, out var book))
            {
                var after = cleaned[Math.Min(cleaned.Length, match.Index + match.Length)..];
                if (after.Contains($"/books/{id}", StringComparison.Ordinal))
                    return string.Empty;
                if (after.TrimStart().StartsWith($"\"{book.Title}\"", StringComparison.OrdinalIgnoreCase)
                    || after.TrimStart().StartsWith($"**\"{book.Title}\"**", StringComparison.OrdinalIgnoreCase)
                    || after.TrimStart().StartsWith($"**{book.Title}**", StringComparison.OrdinalIgnoreCase))
                    return string.Empty;
                return $"[{book.Title}](/books/{id})";
            }
            return string.Empty;
        }).Trim();
    }

    private static AiChatbotReply BuildAiUnavailableReply(bool isReaderAuthenticated) =>
        new(
            "Trợ lý AI Gemini hiện đang tạm quá tải hoặc chưa thể kết nối. Bạn hãy bấm **Thử lại** sau vài giây, hoặc bấm **Yêu cầu hỗ trợ** để nhắn trực tiếp cho nhân viên thư viện nhé.",
            isReaderAuthenticated ? ["/support", "/catalog"] : ["/support", "/login"],
            [],
            PoweredByAi: false,
            FollowUps: [],
            IsError: true,
            Retryable: true);

    private static IReadOnlyList<string> ParseFollowUpItems(string raw) =>
        raw.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.Trim().Trim('"', '\'', '`', '-', '*', ' '))
            .Where(x => x.Length is >= 3 and <= 85)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToList();

    public static IReadOnlyList<ChatbotBookCard> ResolveReplyCards(
        string answer,
        IReadOnlyList<IndexedBookSearchEntry> allBooks,
        IndexedBookSearchEntry? currentBook,
        string? question = null,
        int maxCards = 6)
    {
        if (string.IsNullOrWhiteSpace(answer) || allBooks.Count == 0)
            return [];

        var byId = allBooks.ToDictionary(x => x.Id);
        var orderedMatches = new List<(int Position, int BookId)>();
        var seenIds = new HashSet<int>();

        void AddHit(int position, int bookId)
        {
            if (byId.ContainsKey(bookId) && seenIds.Add(bookId))
                orderedMatches.Add((position, bookId));
        }

        foreach (Match match in BookLinkPattern().Matches(answer))
        {
            if (int.TryParse(match.Groups[1].Value, out var id))
                AddHit(match.Index, id);
        }

        foreach (Match match in BracketIdPattern().Matches(answer))
        {
            if (int.TryParse(match.Groups[1].Value, out var id))
                AddHit(match.Index, id);
        }

        foreach (var book in allBooks.OrderByDescending(x => x.Title.Length))
        {
            if (seenIds.Contains(book.Id) || string.IsNullOrWhiteSpace(book.Title))
                continue;

            var pos = FindMentionPosition(answer, book.Title);
            if (pos >= 0)
                AddHit(pos, book.Id);
        }

        if (orderedMatches.Count > 0)
        {
            return orderedMatches
                .OrderBy(x => x.Position)
                .Select(x => ToCard(byId[x.BookId]))
                .Take(Math.Clamp(maxCards, 1, 8))
                .ToList();
        }

        if (currentBook is not null)
        {
            var normQuestion = SmartSearchHelper.Normalize(question);
            if (answer.Contains(currentBook.Title, StringComparison.OrdinalIgnoreCase)
                || normQuestion.Contains("cuon nay")
                || normQuestion.Contains("sach nay")
                || normQuestion.Contains("quyen nay"))
            {
                return [ToCard(currentBook)];
            }
        }

        return [];
    }

    private static int FindMentionPosition(string answer, string title)
    {
        var comparison = title.Length <= 5 && title.All(char.IsLetter)
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        var idx = 0;
        while (idx < answer.Length)
        {
            var found = answer.IndexOf(title, idx, comparison);
            if (found < 0)
                return -1;

            var leftOk = found == 0 || !char.IsLetterOrDigit(answer[found - 1]);
            var rightIdx = found + title.Length;
            var rightOk = rightIdx >= answer.Length || !char.IsLetterOrDigit(answer[rightIdx]);
            if (leftOk && rightOk)
                return found;

            idx = found + title.Length;
        }
        return -1;
    }

    private static ChatbotBookCard ToCard(IndexedBookSearchEntry b) =>
        new(b.Id, b.Title, b.AuthorName, b.CategoryName, b.AvailableQuantity, b.CoverImagePath);

    public static CatalogQueryAnalysis AnalyzeCatalogQuery(
        IReadOnlyList<IndexedBookSearchEntry> candidates,
        IReadOnlyList<IndexedCategorySearchEntry> categories,
        string query)
    {
        if (candidates.Count == 0)
            return new([], false, false, 4, null);

        var (normQuery, rawTokens) = SmartSearchHelper.PrepareQuery(query);
        if (normQuery.Length == 0)
            return new([], false, false, 4, null);

        var requestedAll = normQuery.Contains("tat ca") || normQuery.Contains("toan bo") || normQuery.Contains("liet ke");
        var limitMatch = RequestedCountPattern().Match(normQuery);
        var requestedLimit = requestedAll
            ? 8
            : (limitMatch.Success && int.TryParse(limitMatch.Groups[1].Value, out var n) ? Math.Clamp(n, 1, 8) : 4);

        // 1. Strict alphabetical starts-with filter ("chữ cái đầu là chữ D", "bắt đầu bằng A"...)
        var letterMatch = StartsWithLetterPattern().Match(normQuery);
        if (letterMatch.Success)
        {
            var ch = letterMatch.Groups[1].Value[0];
            var matchedByInitial = candidates
                .Where(b => !string.IsNullOrEmpty(b.NormTitle) && b.NormTitle[0] == ch)
                .OrderByDescending(b => b.AvailableQuantity > 0)
                .ThenByDescending(b => b.ViewCount)
                .ThenBy(b => b.Id)
                .Take(requestedLimit)
                .Select(ToCard)
                .ToList();

            return new(
                matchedByInitial,
                IsStrictConstraint: true,
                IsBookDiscoveryQuery: true,
                RequestedLimit: requestedLimit,
                ConstraintSummary: $"Tiêu đề bắt đầu bằng chữ '{char.ToUpperInvariant(ch)}'");
        }

        // 2. Strict new arrivals or out-of-stock filters
        if (normQuery.Contains("sach moi") || normQuery.Contains("moi nhap") || normQuery.Contains("moi len ke") || normQuery.Contains("moi cap nhat"))
        {
            var newest = candidates
                .OrderByDescending(b => b.IsNewArrival)
                .ThenByDescending(b => b.CreatedAt)
                .ThenByDescending(b => b.Id)
                .Take(requestedLimit)
                .Select(ToCard)
                .ToList();
            return new(newest, IsStrictConstraint: true, IsBookDiscoveryQuery: true, RequestedLimit: requestedLimit, ConstraintSummary: "Sách mới lên kệ");
        }

        if (normQuery.Contains("het sach") || normQuery.Contains("tam het") || normQuery.Contains("het hang") || normQuery.Contains("het ban"))
        {
            var outOfStock = candidates
                .Where(b => b.AvailableQuantity <= 0)
                .OrderByDescending(b => b.ViewCount)
                .Take(requestedLimit)
                .Select(ToCard)
                .ToList();
            return new(outOfStock, IsStrictConstraint: true, IsBookDiscoveryQuery: true, RequestedLimit: requestedLimit, ConstraintSummary: "Các sách hiện đang tạm hết bản");
        }

        // 3. Detect explicit author or category matches
        var explicitCategory = categories.FirstOrDefault(c => c.NormName.Length >= 4 && normQuery.Contains(c.NormName, StringComparison.Ordinal));
        var contentTokens = rawTokens
            .Where(t => t.Length >= 2 && !VietnameseChatStopwords.Contains(t))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        // Check topic synonym enrichment
        var expandedTerms = new List<string>(contentTokens);
        foreach (var (triggers, targets) in TopicSynonyms)
        {
            if (triggers.Any(tr => normQuery.Contains(tr, StringComparison.Ordinal)))
                expandedTerms.AddRange(targets);
        }

        var scored = new List<(IndexedBookSearchEntry Book, int Score)>();
        foreach (var b in candidates)
        {
            var score = 0;

            if (explicitCategory is not null && b.CategoryId == explicitCategory.Id)
                score += 120;

            if (b.NormAuthor.Length >= 4 && normQuery.Contains(b.NormAuthor, StringComparison.Ordinal))
                score += 150;

            if (b.NormTitle.Length >= 4 && normQuery.Contains(b.NormTitle, StringComparison.Ordinal))
                score += 200;

            foreach (var token in contentTokens)
            {
                if (HasWholeOrPrefixTokenMatch(b.NormTitle, token)) score += 45;
                if (HasWholeOrPrefixTokenMatch(b.NormAuthor, token)) score += 40;
                if (HasWholeOrPrefixTokenMatch(b.NormCategory, token)) score += 32;
                if (HasWholeOrPrefixTokenMatch(b.NormKeywords, token)) score += 26;
                if (HasWholeOrPrefixTokenMatch(b.NormDescription, token)) score += 12;
            }

            foreach (var term in expandedTerms)
            {
                if (b.NormCategory.Contains(term, StringComparison.Ordinal)) score += 38;
                else if (b.NormTitle.Contains(term, StringComparison.Ordinal) || b.NormKeywords.Contains(term, StringComparison.Ordinal)) score += 30;
                else if (b.NormDescription.Contains(term, StringComparison.Ordinal)) score += 12;
            }

            if (score > 0)
            {
                if (b.AvailableQuantity > 0) score += 4;
                scored.Add((b, score));
            }
        }

        if (scored.Count > 0)
        {
            var topMatched = scored
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Book.AvailableQuantity > 0)
                .ThenByDescending(x => x.Book.ViewCount)
                .Take(Math.Max(requestedLimit, 6))
                .Select(x => ToCard(x.Book))
                .ToList();

            var summary = explicitCategory is not null
                ? $"Thể loại: {explicitCategory.Name}"
                : (contentTokens.Length > 0 ? $"Từ khóa liên quan: {string.Join(", ", contentTokens)}" : "Chủ đề phù hợp trong kho");
            return new(topMatched, IsStrictConstraint: explicitCategory is not null, IsBookDiscoveryQuery: true, RequestedLimit: requestedLimit, ConstraintSummary: summary);
        }

        // Only mark open discovery if user genuinely asks for recommendations (and NOT asking rules/account)
        var asksPolicyOrAccount = normQuery.Contains("mat sach") || normQuery.Contains("den bu") || normQuery.Contains("quy dinh")
            || normQuery.Contains("phat") || normQuery.Contains("gia han") || normQuery.Contains("uy tin")
            || normQuery.Contains("phieu") || normQuery.Contains("vietqr") || normQuery.Contains("ho tro")
            || normQuery.Contains("dang ky") || normQuery.Contains("dang nhap") || normQuery.Contains("blog");

        var wantsOpenRecommendation = !asksPolicyOrAccount && (
            normQuery.Contains("goi y") || normQuery.Contains("de xuat") || normQuery.Contains("doc gi")
            || normQuery.Contains("sach hay") || normQuery.Contains("noi bat"));

        return new([], IsStrictConstraint: false, IsBookDiscoveryQuery: wantsOpenRecommendation, RequestedLimit: requestedLimit, ConstraintSummary: null);
    }

    private static bool HasWholeOrPrefixTokenMatch(string normalizedField, string token)
    {
        if (string.IsNullOrEmpty(normalizedField) || string.IsNullOrEmpty(token))
            return false;

        if (normalizedField.StartsWith(token, StringComparison.Ordinal))
            return true;

        var words = normalizedField.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            if (word.Equals(token, StringComparison.Ordinal) || (token.Length >= 3 && word.StartsWith(token, StringComparison.Ordinal)))
                return true;
        }
        return false;
    }

    private static string BuildSystemInstruction(
        SystemSettings settings,
        string? readerSummary,
        CatalogReadSnapshot snapshot,
        CatalogQueryAnalysis queryAnalysis,
        IndexedBookSearchEntry? currentBook)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Bạn là Trợ lý Thư viện AI chuyên nghiệp, ấm áp và am hiểu sách của LibraryHub.Online.");
        sb.AppendLine("Nguyên tắc trò chuyện BẮT BUỘC:");
        sb.AppendLine("- Trả lời đúng trọng tâm câu hỏi của người dùng bằng tiếng Việt tự nhiên, hoàn chỉnh và lịch sự (không trả lời cụt lủn 1-2 từ).");
        sb.AppendLine("- Nếu người dùng hỏi quy định thư viện, cách dùng website, chào hỏi, điểm uy tín hay tài khoản cá nhân (không hỏi tìm/gợi ý sách): chỉ trả lời chính xác vấn đề họ hỏi, KHÔNG tự ý liệt kê 4 cuốn sách không liên quan.");
        sb.AppendLine("- Nếu người dùng đặt điều kiện lọc cụ thể (chữ cái đầu, tác giả, thể loại, tình trạng còn/hết, số lượng N cuốn): PHẢI kiểm tra chính xác từng ký tự/thuộc tính theo kho sách bên dưới. Ví dụ: 'The Dark Forest' bắt đầu bằng chữ 'T', KHÔNG phải chữ 'D'. Nếu trong kho chỉ có X cuốn hoặc 0 cuốn thỏa điều kiện, hãy nói rõ sự thật và KHÔNG điền thêm sách không khớp điều kiện.");
        sb.AppendLine("- Chỉ khẳng định sách 'có trong kho LibraryHub' nếu sách nằm trong danh mục kho bên dưới. Mỗi lần nhắc tên một cuốn sách trong kho, LUÔN dùng định dạng Markdown `[Tên sách](/books/ID)` trực tiếp (KHÔNG bọc dấu `` ` `` quanh link và KHÔNG ghi `[ID:...]`) kèm tác giả và số bản còn lại.");
        sb.AppendLine("- Không tiết lộ cái kết (spoiler). Định dạng gọn gàng với gạch đầu dòng và in đậm từ khóa quan trọng.");
        sb.AppendLine("- TUYỆT ĐỐI KHÔNG dùng cú pháp LaTeX ($$, $, \\text{}, \\times, \\frac). Viết công thức bằng chữ tiếng Việt và ký hiệu thường (ví dụ: `Điểm uy tín = 90 + (2 × chuỗi ngày đọc) - (15 × phiếu quá hạn) - (15 nếu còn nợ phạt)`, giới hạn 20–100).");
        sb.AppendLine("- Đường dẫn chuẩn trong hệ thống: / (Trang chủ & Kệ 3D), /catalog (Kho sách), /blog (Blog & Phòng thảo luận), /me (Tổng quan & Điểm uy tín), /me/cart (Giỏ mượn), /me/borrows (Phiếu mượn đang xử lý), /me/history (Lịch sử phiếu mượn), /me/reservations (Đặt trước), /me/fines (Khoản phạt), /support (Hỗ trợ nhân viên).");
        sb.AppendLine("- BẮT BUỘC dòng cuối cùng của mỗi câu trả lời luôn viết đúng chính tả:");
        sb.AppendLine("  [FOLLOWUPS: Câu hỏi gợi ý 1 | Câu hỏi gợi ý 2 | Câu hỏi gợi ý 3]");
        sb.AppendLine();
        sb.AppendLine("Quy định thư viện hiện hành (chính xác theo hệ thống):");
        sb.AppendLine($"- Mượn tối đa: {settings.MaxBorrowBooks} cuốn | Thời hạn mượn: {settings.BorrowPeriodDays} ngày | Hạn đến nhận sau khi duyệt: {settings.PickupWindowDays} ngày.");
        sb.AppendLine($"- Gia hạn tối đa: {settings.MaxExtensionCount} lần (tối đa {settings.MaxExtensionDays} ngày/lần; không gia hạn được nếu đã hết lượt, đang nợ phạt hoặc có người khác đặt trước sách đó).");
        sb.AppendLine($"- Phạt trễ hạn: {settings.LateFeePerDay:N0}đ/ngày/cuốn | Hư hỏng một phần: đền theo (% hư hỏng × giá bìa niêm yết) | Mất sách hoặc hư hỏng 100%: đền bù 100% giá bìa niêm yết của từng cuốn (cộng phí trễ hạn nếu phiếu đã quá hạn).");
        sb.AppendLine("- Thanh toán phạt: Quét mã VietQR (BIDV) tại /me/fines (tự động gạch nợ 24/7 qua Webhook SePay/Casso hoặc bấm 'Tôi đã chuyển khoản' để thủ thư duyệt).");
        sb.AppendLine("- Khi sách tạm hết (0 cuốn): Độc giả bấm Đặt trước tại trang sách để xếp hàng; cần gặp nhân viên thì vào /support hoặc bấm Yêu cầu hỗ trợ.");

        if (!string.IsNullOrWhiteSpace(readerSummary))
        {
            sb.AppendLine();
            sb.AppendLine(readerSummary);
        }
        else
        {
            sb.AppendLine();
            sb.AppendLine("Trạng thái người dùng: Khách chưa đăng nhập (nếu họ hỏi phiếu mượn, điểm uy tín hay tiền phạt cá nhân, hướng dẫn nhẹ nhàng bấm [Đăng nhập](/login)).");
        }

        if (currentBook is not null)
        {
            sb.AppendLine();
            sb.AppendLine($"Độc giả đang xem chi tiết cuốn: [{currentBook.Title}](/books/{currentBook.Id}) | Tác giả: {currentBook.AuthorName} | Thể loại: {currentBook.CategoryName} | Năm: {currentBook.PublicationYear} | {currentBook.PageCount} trang | Còn sẵn: {currentBook.AvailableQuantity} cuốn.");
            if (!string.IsNullOrWhiteSpace(currentBook.Description))
                sb.AppendLine($"Mô tả cuốn đang xem: {currentBook.Description}");
        }

        if (queryAnalysis.IsStrictConstraint && !string.IsNullOrWhiteSpace(queryAnalysis.ConstraintSummary))
        {
            sb.AppendLine();
            if (queryAnalysis.MatchedBooks.Count > 0)
            {
                sb.AppendLine($"KẾT QUẢ LỌC CHÍNH XÁC TỪ KHO CHO YÊU CẦU ({queryAnalysis.ConstraintSummary}) — {queryAnalysis.MatchedBooks.Count} cuốn khớp:");
                foreach (var b in queryAnalysis.MatchedBooks)
                    sb.AppendLine($"- [{b.Title}](/books/{b.Id}) — {b.Author} | {b.Category} | Còn {b.AvailableQuantity} cuốn");
            }
            else
            {
                sb.AppendLine($"KẾT QUẢ LỌC CHÍNH XÁC TỪ KHO CHO YÊU CẦU ({queryAnalysis.ConstraintSummary}): 0 cuốn khớp. Hãy trả lời trung thực rằng kho hiện không có cuốn nào thỏa điều kiện này.");
            }
        }
        else if (queryAnalysis.MatchedBooks.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine($"CÁC SÁCH LIÊN QUAN NHẤT TỪ KHO ({queryAnalysis.ConstraintSummary ?? "gợi ý phù hợp"}):");
            foreach (var b in queryAnalysis.MatchedBooks)
                sb.AppendLine($"- [{b.Title}](/books/{b.Id}) — {b.Author} | {b.Category} | Còn {b.AvailableQuantity} cuốn");
        }

        if (snapshot.ShelfBooks.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine($"Toàn bộ danh mục sách hiện có trong kho LibraryHub ({snapshot.ShelfBooks.Count} cuốn):");
            foreach (var b in snapshot.ShelfBooks.Take(MaxCatalogBooksInPrompt))
            {
                var desc = string.IsNullOrWhiteSpace(b.Description)
                    ? string.Empty
                    : $" | Mô tả: {(b.Description.Length > 140 ? b.Description[..140] + "…" : b.Description)}";
                var newBadge = b.IsNewArrival ? " | [SÁCH MỚI]" : string.Empty;
                sb.AppendLine($"- [{b.Title}](/books/{b.Id}) — {b.AuthorName} | {b.CategoryName} | Năm {b.PublicationYear} | Còn {b.AvailableQuantity} cuốn{newBadge}{desc}");
            }
        }

        return sb.ToString();
    }

    private static string BuildRequestPayload(
        string systemInstruction,
        string question,
        IReadOnlyList<ChatTurn>? history)
    {
        var contents = new List<object>();
        string? lastRole = null;

        if (history is not null)
        {
            foreach (var turn in history.TakeLast(14))
            {
                if (string.IsNullOrWhiteSpace(turn.Text)) continue;
                var role = string.Equals(turn.Role, "model", StringComparison.OrdinalIgnoreCase)
                    ? "model"
                    : "user";

                if (contents.Count == 0 && role == "model")
                    continue;
                if (role == lastRole)
                    continue;

                var safeText = turn.Text.Length > 1200 ? turn.Text[..1200] : turn.Text;
                contents.Add(new { role, parts = new[] { new { text = safeText } } });
                lastRole = role;
            }
        }

        if (lastRole == "user" && contents.Count > 0)
            contents.RemoveAt(contents.Count - 1);

        contents.Add(new { role = "user", parts = new[] { new { text = question } } });

        var body = new
        {
            systemInstruction = new { parts = new[] { new { text = systemInstruction } } },
            contents,
            generationConfig = new
            {
                temperature = 0.65,
                maxOutputTokens = 4096
            }
        };
        return JsonSerializer.Serialize(body);
    }

    private sealed record GeminiGenerationResult(string Text, string? FinishReason);

    private async Task<GeminiGenerationResult?> TryCallGeminiWithRetryAsync(
        string apiKey,
        string model,
        string jsonPayload,
        CancellationToken ct)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            if (attempt > 0)
                await Task.Delay(RetryDelaysMs[attempt - 1], ct);

            try
            {
                var client = httpFactory.CreateClient("Gemini");
                var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
                using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
                req.Headers.Add("x-goog-api-key", apiKey);
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                req.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                using var resp = await client.SendAsync(req, ct);
                if (!resp.IsSuccessStatusCode)
                {
                    logger.LogWarning("Gemini API returned status {StatusCode} for model {Model} (attempt {Attempt}).", (int)resp.StatusCode, model, attempt + 1);
                    if (IsTransientStatus(resp.StatusCode))
                        continue;
                    return null;
                }

                await using var stream = await resp.Content.ReadAsStreamAsync(ct);
                var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                var (text, finishReason) = ExtractChunkFromGeminiDocument(json);
                text = text.Trim();
                return string.IsNullOrWhiteSpace(text) ? null : new GeminiGenerationResult(text, finishReason);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                if (ct.IsCancellationRequested) return null;
                logger.LogWarning("Gemini request error on model {Model} attempt {Attempt} ({ExceptionType}).", model, attempt + 1, ex.GetType().Name);
            }
        }
        return null;
    }

    private async Task<(HttpResponseMessage? Response, bool ShouldRetry)> OpenGeminiStreamAsync(
        string apiKey,
        string model,
        string jsonPayload,
        CancellationToken ct)
    {
        try
        {
            var client = httpFactory.CreateClient("Gemini");
            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:streamGenerateContent?alt=sse";
            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Headers.Add("x-goog-api-key", apiKey);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            req.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var status = resp.StatusCode;
                resp.Dispose();
                logger.LogWarning("Gemini SSE returned status {StatusCode} for model {Model}.", (int)status, model);
                return (null, IsTransientStatus(status));
            }
            return (resp, false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            if (ct.IsCancellationRequested) return (null, false);
            logger.LogWarning("Gemini SSE connection error on model {Model} ({ExceptionType}).", model, ex.GetType().Name);
            return (null, true);
        }
    }

    private static bool IsTransientStatus(HttpStatusCode status) =>
        status is HttpStatusCode.TooManyRequests
            or HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

    private static (string Text, string? FinishReason) ExtractChunkFromGeminiPayload(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return ExtractChunkFromGeminiDocument(doc);
        }
        catch (JsonException)
        {
            return (string.Empty, null);
        }
    }

    private static (string Text, string? FinishReason) ExtractChunkFromGeminiDocument(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            return (string.Empty, null);

        var firstCandidate = candidates[0];
        string? finishReason = firstCandidate.TryGetProperty("finishReason", out var reasonEl)
            && reasonEl.ValueKind == JsonValueKind.String
            ? reasonEl.GetString()
            : null;

        if (!firstCandidate.TryGetProperty("content", out var contentElement)
            || !contentElement.TryGetProperty("parts", out var parts)
            || parts.ValueKind != JsonValueKind.Array)
            return (string.Empty, finishReason);

        var textBuilder = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("thought", out var isThought) && isThought.ValueKind == JsonValueKind.True)
                continue;
            if (part.TryGetProperty("text", out var txt))
                textBuilder.Append(txt.GetString());
        }
        return (textBuilder.ToString(), finishReason);
    }

    private static IReadOnlyList<string> BuildSuggestedActions(
        string question,
        IReadOnlyList<ChatbotBookCard> books,
        bool isReaderAuthenticated)
    {
        var list = new List<string>();
        var q = SmartSearchHelper.Normalize(question);
        if (q.Contains("muon") || q.Contains("gio")) list.Add("/me/cart");
        if (q.Contains("phieu") || q.Contains("han") || q.Contains("tra") || q.Contains("uy tin"))
            list.Add(isReaderAuthenticated ? "/me" : "/login");
        if (q.Contains("dat truoc") || q.Contains("cho")) list.Add("/me/reservations");
        if (q.Contains("phat") || q.Contains("tien")) list.Add("/me/fines");
        if (q.Contains("ho tro") || q.Contains("nhan vien")) list.Add("/support");
        if (q.Contains("blog") || q.Contains("thao luan") || q.Contains("dien dan") || q.Contains("review")) list.Add("/blog");
        if (books.Count == 0 && !list.Contains("/catalog", StringComparer.OrdinalIgnoreCase))
            list.Add("/catalog");
        return list.Distinct(StringComparer.OrdinalIgnoreCase).Take(3).ToList();
    }
}
