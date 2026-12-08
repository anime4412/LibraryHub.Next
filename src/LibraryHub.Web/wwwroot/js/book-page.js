const host = document.querySelector(".book-detail");
const message = document.querySelector("#book-message");
document.querySelector("#borrow-cart-add-form")?.addEventListener("submit", async event => {
  event.preventDefault();
  const form = event.currentTarget;
  const button = form.querySelector("[type=submit]");
  if (!LibraryHub.setBusy(button, true)) return;
  LibraryHub.saveWorkpoint?.({ selector: "#book-actions", action: "borrow", bookId: Number(host?.dataset.bookId) });
  try {
    const item = await LibraryHub.request(form.action, {
      method: "POST",
      body: new FormData(form)
    });
    const result = LibraryHubBorrowCart.add(item);
    LibraryHub.message(message, result.message, result.error);
  } catch (error) {
    if (!error.authenticationRedirected) LibraryHub.message(message, error.message, true);
  } finally {
    LibraryHub.setBusy(button, false);
  }
});
document.querySelector("#share-book")?.addEventListener("click", async event => {
  const button = event.currentTarget;
  if (!LibraryHub.setBusy(button, true)) return;
  try {
    await LibraryHub.request(`/api/v1/share?url=${encodeURIComponent(location.href)}`);
    if (navigator.share) {
      await navigator.share({ title: host.dataset.bookTitle, url: location.href });
      LibraryHub.message(message, "Đã mở bảng chia sẻ.");
    } else {
      await navigator.clipboard.writeText(location.href);
      LibraryHub.message(message, "Đã sao chép liên kết sách.");
    }
  } catch (error) {
    if (error.name !== "AbortError") LibraryHub.message(message, "Không thể chia sẻ lúc này. Vui lòng sao chép địa chỉ trên thanh trình duyệt.", true);
  } finally { LibraryHub.setBusy(button, false); }
});
document.querySelectorAll(".api-button").forEach((button) => button.addEventListener("click", async () => {
  let completedLabel = null;
  if (!LibraryHub.setBusy(button, true)) return;
  LibraryHub.saveWorkpoint?.({ selector: button.id ? `#${button.id}` : "#book-actions", action: button.id || "api", bookId: Number(host?.dataset.bookId) });
  try {
    const body = button.dataset.body || "{}";
    const result = await LibraryHub.request(button.dataset.endpoint, { method: button.dataset.method || "POST", body });
    if (button.id === "favorite-book" && result) completedLabel = result.favorite ? "♥ Đã yêu thích" : "♡ Yêu thích";
    LibraryHub.message(message, "Thao tác đã hoàn thành.");
  } catch (error) {
    if (!error.authenticationRedirected) LibraryHub.message(message, error.message, true);
  }
  finally {
    LibraryHub.setBusy(button, false);
    if (completedLabel) button.textContent = completedLabel;
  }
}));

document.querySelectorAll(".comment-like-btn").forEach((btn) => {
  btn.addEventListener("click", async () => {
    const id = btn.dataset.commentId;
    LibraryHub.saveWorkpoint?.({ selector: `#comment-${id}` });
    try {
      const res = await LibraryHub.request(`/api/v1/comments/${id}/like`, { method: "POST" });
      if (res) btn.innerHTML = `${res.liked ? "♥" : "♡"} <span>${res.likes}</span>`;
    } catch (error) {
      if (!error.authenticationRedirected) LibraryHub.message(message, error.message, true);
    }
  });
});

document.querySelectorAll(".comment-report-btn").forEach((btn) => {
  btn.addEventListener("click", async () => {
    const id = Number(btn.dataset.commentId);
    const reason = prompt("Nhập lý do báo cáo vi phạm (tối đa 500 ký tự):", "Nội dung không phù hợp");
    if (!reason || !reason.trim()) return;
    if (!LibraryHub.setBusy(btn, true)) return;
    try {
      await LibraryHub.request("/api/v1/comments/report", {
        method: "POST",
        body: JSON.stringify({ bookCommentId: id, profileCommentId: null, reason: reason.trim() })
      });
      LibraryHub.message(message, "Đã gửi báo cáo bình luận tới bộ phận kiểm duyệt.");
      btn.textContent = "Đã báo cáo";
      btn.disabled = true;
    } catch (error) {
      LibraryHub.setBusy(btn, false);
      if (!error.authenticationRedirected) LibraryHub.message(message, error.message, true);
    }
  });
});
const bindCommunityForm = (selector, endpoint, success, reload = false) => {
  document.querySelector(selector)?.addEventListener("submit", async event => {
    event.preventDefault();
    const button = event.currentTarget.querySelector("[type=submit]");
    if (!LibraryHub.setBusy(button, true)) return;
    try {
      await LibraryHub.request(endpoint, {
        method: "POST", body: JSON.stringify(LibraryHub.formBody(event.currentTarget))
      });
      LibraryHub.message(message, success);
      if (reload) setTimeout(() => LibraryHub.reload(), 500);
    } catch (error) { LibraryHub.message(message, error.message, true); }
    finally { LibraryHub.setBusy(button, false); }
  });
};
bindCommunityForm("#rating-form", `/api/v1/books/${host.dataset.bookId}/ratings`, "Đã lưu đánh giá.");
bindCommunityForm("#comment-form", `/api/v1/books/${host.dataset.bookId}/comments`, "Đã đăng bình luận.", true);

(() => {
  const section = document.querySelector("#book-ai-insights");
  const bookId = Number(host?.dataset.bookId);
  if (!section || !bookId) return;

  const contentEl = section.querySelector("#ai-insights-content");
  const badgeEl = section.querySelector("#ai-insights-badge");
  const refreshBtn = section.querySelector("#refresh-ai-insights");

  const createEl = (tag, className, text) => {
    const el = document.createElement(tag);
    if (className) el.className = className;
    if (text !== undefined) el.textContent = text;
    return el;
  };

  const renderSkeleton = () => {
    if (!contentEl) return;
    contentEl.replaceChildren();
    for (let i = 0; i < 3; i++) {
      const card = createEl("article", "panel ai-insight-card ai-insight-skeleton");
      card.setAttribute("aria-hidden", "true");
      card.append(
        createEl("div", "ai-skel-line is-short"),
        createEl("div", "ai-skel-line"),
        createEl("div", "ai-skel-line"),
        createEl("div", "ai-skel-line is-mid")
      );
      contentEl.append(card);
    }
  };

  const renderInsights = (data) => {
    if (!contentEl || !data) return;
    contentEl.replaceChildren();

    const storyCard = createEl("article", "panel ai-insight-card");
    const storyTop = createEl("div", "ai-insight-top");
    storyTop.append(
      createEl("span", "ai-insight-kicker", "01 · ĐIỂM HAY CỦA CÂU CHUYỆN"),
      createEl("span", "ai-spoiler-tag", "Không spoiler")
    );
    storyCard.append(
      storyTop,
      createEl("h3", "", "Mạch truyện & Nội dung cốt lõi"),
      createEl("p", "ai-insight-copy", data.storyHighlights || "")
    );

    const bookCard = createEl("article", "panel ai-insight-card");
    const bookTop = createEl("div", "ai-insight-top");
    bookTop.append(createEl("span", "ai-insight-kicker", "02 · ĐIỂM HAY CỦA CUỐN SÁCH"));
    bookCard.append(
      bookTop,
      createEl("h3", "", "Văn phong, cấu trúc & Giá trị"),
      createEl("p", "ai-insight-copy", data.bookHighlights || "")
    );
    if (Array.isArray(data.keyTakeaways) && data.keyTakeaways.length > 0) {
      const list = createEl("ul", "ai-takeaways");
      data.keyTakeaways.forEach((item) => {
        if (item) list.append(createEl("li", "", item));
      });
      if (list.childElementCount > 0) bookCard.append(list);
    }

    const audienceCard = createEl("article", "panel ai-insight-card ai-insight-accent");
    const audienceTop = createEl("div", "ai-insight-top");
    audienceTop.append(createEl("span", "ai-insight-kicker", "03 · DÀNH CHO BẠN"));
    audienceCard.append(
      audienceTop,
      createEl("h3", "", "Đối tượng phù hợp & Thông điệp"),
      createEl("p", "ai-insight-copy", data.audienceAndMessage || "")
    );

    contentEl.append(storyCard, bookCard, audienceCard);

    if (badgeEl) {
      badgeEl.classList.toggle("is-ai", !!data.poweredByAi);
      badgeEl.classList.toggle("is-fallback", !data.poweredByAi);
      badgeEl.textContent = data.poweredByAi
        ? (data.fromCache ? "Gemini AI · Đã lưu đệm" : "Gemini AI · Trực tiếp")
        : "Tóm tắt gợi ý";
    }
  };

  const renderError = () => {
    if (!contentEl) return;
    contentEl.replaceChildren(
      createEl("p", "empty-inline", "Không thể tải phân tích AI lúc này. Bạn có thể bấm “Tạo lại góc nhìn khác” để thử lại.")
    );
    if (badgeEl) {
      badgeEl.classList.remove("is-ai");
      badgeEl.classList.add("is-fallback");
      badgeEl.textContent = "Tạm gián đoạn";
    }
  };

  const loadInsights = async (refresh = false) => {
    if (refreshBtn) {
      refreshBtn.disabled = true;
      refreshBtn.textContent = "Đang phân tích…";
    }
    if (badgeEl) {
      badgeEl.classList.remove("is-ai", "is-fallback");
      badgeEl.textContent = "Đang phân tích…";
    }
    if (refresh) renderSkeleton();

    try {
      const url = `/api/v1/books/${bookId}/ai-insights${refresh ? "?refresh=true" : ""}`;
      const res = await fetch(url, { headers: { Accept: "application/json" } });
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      const data = await res.json();
      renderInsights(data);
    } catch {
      renderError();
    } finally {
      if (refreshBtn) {
        refreshBtn.disabled = false;
        refreshBtn.textContent = "Tạo lại góc nhìn khác";
      }
    }
  };

  refreshBtn?.addEventListener("click", () => loadInsights(true));
  loadInsights(false);
})();
