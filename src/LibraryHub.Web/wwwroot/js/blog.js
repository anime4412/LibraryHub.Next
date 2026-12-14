(() => {
  const HEART_SVG = '<svg viewBox="0 0 24 24" width="13" height="13" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M19 14c1.49-1.46 3-3.21 3-5.5A5.5 5.5 0 0 0 16.5 3c-1.76 0-3 .5-4.5 2-1.5-1.5-2.74-2-4.5-2A5.5 5.5 0 0 0 2 8.5c0 2.3 1.5 4.05 3 5.5l7 7Z"/></svg>';
  const HEART_FILLED_SVG = '<svg viewBox="0 0 24 24" width="13" height="13" fill="currentColor" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M19 14c1.49-1.46 3-3.21 3-5.5A5.5 5.5 0 0 0 16.5 3c-1.76 0-3 .5-4.5 2-1.5-1.5-2.74-2-4.5-2A5.5 5.5 0 0 0 2 8.5c0 2.3 1.5 4.05 3 5.5l7 7Z"/></svg>';
  const CHAT_SVG = '<svg viewBox="0 0 24 24" width="12" height="12" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>';

  const escapeHtml = (str) => String(str ?? "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");

  const roleBadgeClass = (role) => {
    if (role === "Quản trị viên") return "is-admin";
    if (role === "Thủ thư") return "is-staff";
    return "is-reader";
  };

  const compressImageToWebp = (file) => new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onerror = () => reject(new Error("Không thể đọc tệp ảnh."));
    reader.onload = () => {
      const img = new Image();
      img.onerror = () => reject(new Error("Tệp ảnh không hợp lệ."));
      img.onload = () => {
        const maxWidth = 960;
        const scale = img.width > maxWidth ? maxWidth / img.width : 1;
        const w = Math.max(1, Math.round(img.width * scale));
        const h = Math.max(1, Math.round(img.height * scale));
        const canvas = document.createElement("canvas");
        canvas.width = w;
        canvas.height = h;
        const ctx = canvas.getContext("2d");
        if (!ctx) return reject(new Error("Trình duyệt không hỗ trợ nén ảnh."));
        ctx.drawImage(img, 0, 0, w, h);
        let uri = canvas.toDataURL("image/webp", 0.82);
        if (!uri.startsWith("data:image/webp")) {
          uri = canvas.toDataURL("image/jpeg", 0.82);
        }
        if (uri.length > 480_000) {
          uri = canvas.toDataURL("image/jpeg", 0.68);
        }
        resolve(uri);
      };
      img.src = String(reader.result || "");
    };
    reader.readAsDataURL(file);
  });

  // ===== 1. Blog Index: Create Post Modal & Live "Tim bạn thích" Shelf =====
  const indexWorkspace = document.querySelector(".blog-workspace[data-blog-index='true']");
  const composeDialog = document.querySelector("#blog-create-dialog");
  const composeForm = document.querySelector("#blog-create-form");
  const composeError = document.querySelector("#blog-compose-error");
  const imageFileInput = document.querySelector("#blog-image-file");
  const imageUrlInput = document.querySelector("#blog-image-url");
  const imagePreviewWrap = document.querySelector("#blog-image-preview-wrap");
  const imagePreview = document.querySelector("#blog-image-preview");
  const imageClearBtn = document.querySelector("#blog-image-clear");
  let compressedDataUri = "";

  const openCompose = () => {
    if (!composeDialog) return;
    if (composeError) composeError.hidden = true;
    if (!composeDialog.open) composeDialog.showModal();
    composeForm?.querySelector('input[name="title"]')?.focus();
  };

  const closeCompose = () => {
    if (composeDialog?.open) composeDialog.close();
  };

  document.querySelectorAll("#open-blog-compose, .js-open-blog-compose").forEach((btn) => {
    btn.addEventListener("click", openCompose);
  });
  composeDialog?.querySelectorAll("[data-close-blog-dialog]").forEach((btn) => {
    btn.addEventListener("click", closeCompose);
  });
  composeDialog?.addEventListener("click", (e) => {
    if (e.target === composeDialog) closeCompose();
  });

  imageFileInput?.addEventListener("change", async () => {
    const file = imageFileInput.files?.[0];
    if (!file) return;
    if (composeError) composeError.hidden = true;
    try {
      compressedDataUri = await compressImageToWebp(file);
      if (imageUrlInput) imageUrlInput.value = "";
      if (imagePreview) imagePreview.src = compressedDataUri;
      if (imagePreviewWrap) imagePreviewWrap.hidden = false;
    } catch (err) {
      compressedDataUri = "";
      if (composeError) {
        composeError.textContent = err.message || "Không thể xử lý ảnh tải lên.";
        composeError.hidden = false;
      }
    }
  });

  imageClearBtn?.addEventListener("click", () => {
    compressedDataUri = "";
    if (imageFileInput) imageFileInput.value = "";
    if (imageUrlInput) imageUrlInput.value = "";
    if (imagePreviewWrap) imagePreviewWrap.hidden = true;
  });

  composeForm?.addEventListener("submit", async (e) => {
    e.preventDefault();
    if (composeError) composeError.hidden = true;
    const submitBtn = composeForm.querySelector('[type="submit"]');
    if (!submitBtn || submitBtn.disabled) return;
    const originalText = submitBtn.textContent;
    submitBtn.disabled = true;
    submitBtn.textContent = "Đang tạo phòng…";

    const fd = new FormData(composeForm);
    const rawBookId = String(fd.get("bookId") || "").trim();
    const payload = {
      title: String(fd.get("title") || "").trim(),
      topic: String(fd.get("topic") || "Thảo luận").trim(),
      content: String(fd.get("content") || "").trim(),
      bookId: rawBookId ? Number(rawBookId) : null,
      imageUrl: compressedDataUri ? null : (String(fd.get("imageUrl") || "").trim() || null),
      imageDataUri: compressedDataUri || null
    };

    try {
      const res = await LibraryHub.request("/api/v1/blog/posts", {
        method: "POST",
        body: JSON.stringify(payload)
      });
      closeCompose();
      window.__LH_SPA_CLEAR_CACHE__?.();
      LibraryHub.navigate(res.url || `/blog/${res.id}`, { bypassCache: true });
    } catch (err) {
      submitBtn.disabled = false;
      submitBtn.textContent = originalText;
      if (composeError) {
        composeError.textContent = err.message || "Không thể đăng bài lúc này.";
        composeError.hidden = false;
      }
    }
  });

  const renderIndexLikedShelf = (myLikedPosts) => {
    const listEl = document.querySelector("#blog-liked-list");
    const emptyEl = document.querySelector("#blog-liked-empty");
    const totalEl = document.querySelector("#blog-liked-total");
    const pillCountEl = document.querySelector("#blog-pill-liked-count");
    const items = Array.isArray(myLikedPosts) ? myLikedPosts : [];

    if (totalEl) totalEl.textContent = String(items.length);
    if (pillCountEl) pillCountEl.textContent = String(items.length);
    if (!listEl || !emptyEl) return;

    if (items.length === 0) {
      listEl.innerHTML = "";
      listEl.hidden = true;
      emptyEl.hidden = false;
      return;
    }

    listEl.innerHTML = items.map((p) => `
      <div class="blog-liked-mini-card" data-liked-card-id="${Number(p.id)}">
        <div class="blog-liked-mini-top">
          <span class="blog-topic-tag">${escapeHtml(p.topic)}</span>
          <button type="button"
                  class="blog-card-like-btn js-blog-toggle-like is-liked"
                  data-post-id="${Number(p.id)}"
                  data-liked="true"
                  aria-pressed="true"
                  title="Bỏ thả tim">
            ${HEART_SVG}
            <span class="js-like-count">${Number(p.likeCount)}</span>
          </button>
        </div>
        <a class="blog-liked-mini-title" href="/blog/${Number(p.id)}">${escapeHtml(p.title)}</a>
        <div class="blog-liked-mini-foot">
          <span>${escapeHtml(p.authorDisplayName)}</span>
          <span class="blog-stat-item">${CHAT_SVG} ${Number(p.messageCount)}</span>
        </div>
      </div>`).join("");
    listEl.hidden = false;
    emptyEl.hidden = true;
  };

  indexWorkspace?.addEventListener("click", async (e) => {
    const btn = e.target.closest?.(".js-blog-toggle-like");
    if (!btn) return;
    if (btn.dataset.requireLogin === "true") {
      LibraryHub.navigate("/login?returnUrl=/blog");
      return;
    }
    const targetPostId = Number(btn.dataset.postId || 0);
    if (!targetPostId || btn.disabled) return;

    const matchingButtons = [...indexWorkspace.querySelectorAll(`.js-blog-toggle-like[data-post-id="${targetPostId}"]`)];
    matchingButtons.forEach((b) => { b.disabled = true; });
    try {
      const res = await LibraryHub.request(`/api/v1/blog/posts/${targetPostId}/like`, { method: "POST" });
      const liked = Boolean(res.liked);
      const count = Number(res.likeCount ?? 0);

      matchingButtons.forEach((b) => {
        b.dataset.liked = String(liked);
        b.setAttribute("aria-pressed", String(liked));
        b.classList.toggle("is-liked", liked);
        b.title = liked ? "Bỏ thả tim" : "Thả tim bài viết";
        const cEl = b.querySelector(".js-like-count");
        if (cEl) cEl.textContent = String(count);
        b.classList.remove("is-popping");
        void b.offsetWidth;
        b.classList.add("is-popping");
      });

      renderIndexLikedShelf(res.myLikedPosts);
      if (indexWorkspace.dataset.onlyLiked === "true" && !liked) {
        indexWorkspace.querySelector(`.blog-card[data-blog-card-id="${targetPostId}"]`)?.remove();
        if (!indexWorkspace.querySelector(".blog-card")) {
          LibraryHub.reload({ preserveScroll: false });
        }
      }
      LibraryHub.notify(liked ? "Đã thả tim và lưu vào mục Tim bạn thích." : "Đã bỏ thả tim bài viết.");
    } catch (err) {
      LibraryHub.notify(err.message || "Không thể cập nhật lượt thả tim.", true);
    } finally {
      indexWorkspace.querySelectorAll(`.js-blog-toggle-like[data-post-id="${targetPostId}"]`).forEach((b) => {
        b.disabled = false;
      });
    }
  });

  // ===== 2. Blog Detail & Realtime Discussion Room =====
  const detailRoot = document.querySelector(".blog-detail-page");
  if (!detailRoot) return;

  const postId = Number(detailRoot.dataset.blogPostId || 0);
  if (!postId) return;

  const currentAccountId = (detailRoot.dataset.currentAccountId || "").toLowerCase();
  const isAuth = detailRoot.dataset.isAuth === "true";
  const canManage = detailRoot.dataset.canManage === "true";

  const detailMessageEl = document.querySelector("#blog-detail-message");
  const chatList = document.querySelector("#blog-chat-list");
  const chatForm = document.querySelector("#blog-chat-form");
  const chatInput = document.querySelector("#blog-chat-input");
  const replyToIdInput = document.querySelector("#blog-reply-to-id");
  const replyBar = document.querySelector("#blog-reply-bar");
  const replyAuthorEl = document.querySelector("#blog-reply-author");
  const replyPreviewEl = document.querySelector("#blog-reply-preview");
  const replyCancelBtn = document.querySelector("#blog-reply-cancel");
  const onlineCountEl = document.querySelector("#blog-online-count");
  const messageCountEl = document.querySelector("#blog-message-count");
  const likeBtn = document.querySelector("#blog-like-btn");
  const shareBtn = document.querySelector("#blog-share-btn");
  const pinBtn = document.querySelector("#blog-pin-btn");
  const lockBtn = document.querySelector("#blog-lock-btn");
  const editPostBtn = document.querySelector("#blog-edit-post-btn");
  const deletePostBtn = document.querySelector("#blog-delete-post-btn");
  const pinnedBadge = document.querySelector("#blog-pinned-badge");
  const lockedBadge = document.querySelector("#blog-locked-badge");
  const lockedNotice = document.querySelector("#blog-chat-locked-notice");

  const showNotice = (text, isError = false) => {
    if (window.LibraryHub?.message && detailMessageEl) {
      LibraryHub.message(detailMessageEl, text, isError);
    } else if (window.LibraryHub?.notify) {
      LibraryHub.notify(text, isError);
    }
  };

  // Wire "+ Giỏ mượn" button on attached book card
  const cartBtn = detailRoot.querySelector("[data-blog-add-cart]");
  if (cartBtn) {
    const bookId = Number(cartBtn.dataset.blogAddCart || 0);
    const title = cartBtn.dataset.bookTitle || "Sách";
    const availableQuantity = Number(cartBtn.dataset.bookAvailable || 0);

    const syncCartButtonState = () => {
      if (!window.LibraryHubBorrowCart || !bookId) return;
      const inCart = window.LibraryHubBorrowCart.read().some((x) => x.bookId === bookId);
      if (inCart) {
        cartBtn.textContent = "Đã trong giỏ mượn";
        cartBtn.dataset.inCart = "true";
      }
    };
    syncCartButtonState();

    cartBtn.addEventListener("click", () => {
      if (cartBtn.dataset.inCart === "true") {
        LibraryHub.navigate("/me/cart");
        return;
      }
      if (!window.LibraryHubBorrowCart) {
        LibraryHub.navigate(`/books/${bookId}`);
        return;
      }
      const res = window.LibraryHubBorrowCart.add({ bookId, title, availableQuantity });
      LibraryHub.notify(res.message, res.error);
      if (!res.error) {
        cartBtn.textContent = "Đã trong giỏ mượn";
        cartBtn.dataset.inCart = "true";
      }
    });
  }

  // Share room link button
  shareBtn?.addEventListener("click", async () => {
    const url = location.href;
    try {
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(url);
      }
      LibraryHub.notify("Đã sao chép liên kết phòng thảo luận.");
    } catch {
      LibraryHub.notify(`Liên kết phòng: ${url}`);
    }
  });

  // Render Live Like Breakdown & "Tim bạn thích" on Detail page
  const renderDetailLikeBreakdown = (likeCount, isLikedByMe, recentLikers) => {
    const summaryEl = document.querySelector("#blog-like-summary");
    const chipsEl = document.querySelector("#blog-likers-chips");
    const count = Math.max(0, Number(likeCount || 0));
    const list = Array.isArray(recentLikers) ? recentLikers : [];

    if (summaryEl) {
      if (count <= 0) {
        summaryEl.textContent = "Chưa có lượt thả tim nào — hãy là người đầu tiên thả tim bài viết này.";
      } else if (isLikedByMe) {
        summaryEl.textContent = count === 1
          ? "Bạn đã thả tim bài viết này."
          : `Bạn và ${count - 1} độc giả khác đã thả tim bài viết này.`;
      } else {
        summaryEl.textContent = `${count} lượt thả tim từ cộng đồng độc giả.`;
      }
    }

    if (chipsEl) {
      const sorted = [...list].sort((a, b) => {
        const aMe = currentAccountId && String(a.accountId || "").toLowerCase() === currentAccountId ? 1 : 0;
        const bMe = currentAccountId && String(b.accountId || "").toLowerCase() === currentAccountId ? 1 : 0;
        return bMe - aMe;
      });
      const extra = Math.max(0, count - sorted.length);
      let html = sorted.map((l) => {
        const isMe = Boolean(currentAccountId && String(l.accountId || "").toLowerCase() === currentAccountId);
        const label = isMe ? `${l.displayName} (Bạn)` : l.displayName;
        return `<span class="blog-liker-chip${isMe ? " is-me" : ""}">
          <strong>${escapeHtml(label)}</strong>
          <small class="blog-role-badge ${roleBadgeClass(l.roleLabel)}">${escapeHtml(l.roleLabel || "Độc giả")}</small>
        </span>`;
      }).join("");
      if (extra > 0) {
        html += `<span class="blog-liker-chip is-more">+${extra} độc giả khác</span>`;
      }
      chipsEl.innerHTML = html;
    }
  };

  const renderDetailMyLikes = (myLikedPosts) => {
    const listEl = document.querySelector("#blog-detail-liked-list");
    const emptyEl = document.querySelector("#blog-detail-liked-empty");
    const countEl = document.querySelector("#blog-detail-liked-count");
    const items = Array.isArray(myLikedPosts) ? myLikedPosts : [];

    if (countEl) countEl.textContent = String(items.length);
    if (!listEl || !emptyEl) return;

    if (items.length === 0) {
      listEl.innerHTML = "";
      listEl.hidden = true;
      emptyEl.hidden = false;
      return;
    }

    listEl.innerHTML = items.map((item) => `
      <a class="blog-related-item${Number(item.id) === postId ? " is-current" : ""}" href="/blog/${Number(item.id)}">
        <div>
          <span class="blog-topic-tag">${escapeHtml(item.topic)}</span>
          <strong>${escapeHtml(item.title)}</strong>
        </div>
        <small class="blog-stat-item">${HEART_FILLED_SVG} ${Number(item.likeCount)}</small>
      </a>`).join("");
    listEl.hidden = false;
    emptyEl.hidden = true;
  };

  // Real Like button (no LibraryHub.setBusy innerHTML wipe!)
  likeBtn?.addEventListener("click", async () => {
    if (likeBtn.dataset.requireLogin === "true") {
      LibraryHub.navigate(`/login?returnUrl=/blog/${postId}`);
      return;
    }
    if (likeBtn.disabled) return;
    likeBtn.disabled = true;
    try {
      const res = await LibraryHub.request(`/api/v1/blog/posts/${postId}/like`, { method: "POST" });
      const liked = Boolean(res.liked);
      const count = Number(res.likeCount ?? 0);
      const likeCountEl = document.querySelector("#blog-like-count");
      const likeLabelEl = document.querySelector("#blog-like-label");

      if (likeCountEl) likeCountEl.textContent = String(count);
      if (likeLabelEl) likeLabelEl.textContent = liked ? "Đã thả tim" : "Thích bài viết";
      likeBtn.dataset.liked = String(liked);
      likeBtn.setAttribute("aria-pressed", String(liked));
      likeBtn.classList.toggle("button-secondary", !liked);
      likeBtn.classList.remove("is-popping");
      void likeBtn.offsetWidth;
      likeBtn.classList.add("is-popping");

      renderDetailLikeBreakdown(count, liked, res.recentLikers);
      renderDetailMyLikes(res.myLikedPosts);
      LibraryHub.notify(liked ? "Đã thả tim và lưu vào mục Tim bạn thích." : "Đã bỏ thả tim bài viết.");
    } catch (err) {
      showNotice(err.message || "Không thể cập nhật lượt thích.", true);
    } finally {
      likeBtn.disabled = false;
    }
  });

  // Real Pin button (no setBusy wipe!)
  pinBtn?.addEventListener("click", async () => {
    if (pinBtn.disabled) return;
    pinBtn.disabled = true;
    try {
      const res = await LibraryHub.request(`/api/v1/blog/posts/${postId}/pin`, { method: "POST" });
      const pinned = Boolean(res.isPinned);
      pinBtn.dataset.pinned = String(pinned);
      pinBtn.textContent = pinned ? "Bỏ ghim" : "Ghim bài";
      if (pinnedBadge) pinnedBadge.hidden = !pinned;
      showNotice(pinned ? "Đã ghim bài viết lên đầu trang Blog." : "Đã bỏ ghim bài viết.");
    } catch (err) {
      showNotice(err.message || "Không thể thay đổi trạng thái ghim.", true);
    } finally {
      pinBtn.disabled = false;
    }
  });

  const applyLockState = (locked) => {
    detailRoot.dataset.isLocked = String(locked);
    if (lockedBadge) lockedBadge.hidden = !locked;
    if (lockBtn) {
      lockBtn.dataset.locked = String(locked);
      lockBtn.textContent = locked ? "Mở lại chat" : "Khóa chat";
    }
    if (lockedNotice) lockedNotice.hidden = !locked || canManage;
    if (chatForm) chatForm.hidden = locked && !canManage;
  };

  // Real Lock Chat button (no setBusy wipe!)
  lockBtn?.addEventListener("click", async () => {
    if (lockBtn.disabled) return;
    lockBtn.disabled = true;
    try {
      const res = await LibraryHub.request(`/api/v1/blog/posts/${postId}/lock-chat`, { method: "POST" });
      applyLockState(Boolean(res.isChatLocked));
      showNotice(res.isChatLocked ? "Đã khóa tin nhắn mới trong phòng thảo luận." : "Đã mở lại phòng thảo luận.");
    } catch (err) {
      showNotice(err.message || "Không thể thay đổi trạng thái phòng chat.", true);
    } finally {
      lockBtn.disabled = false;
    }
  });

  // Real Edit Post modal
  const editDialog = document.querySelector("#blog-edit-dialog");
  const editForm = document.querySelector("#blog-edit-form");
  const editError = document.querySelector("#blog-edit-error");
  const editImageFile = document.querySelector("#blog-edit-image-file");
  let editCompressedDataUri = "";

  editPostBtn?.addEventListener("click", () => {
    if (!editDialog) return;
    if (editError) editError.hidden = true;
    if (!editDialog.open) editDialog.showModal();
  });
  editDialog?.querySelectorAll("[data-close-edit-dialog]").forEach((btn) => {
    btn.addEventListener("click", () => editDialog.close());
  });
  editDialog?.addEventListener("click", (e) => {
    if (e.target === editDialog) editDialog.close();
  });

  editImageFile?.addEventListener("change", async () => {
    const file = editImageFile.files?.[0];
    if (!file) return;
    try {
      editCompressedDataUri = await compressImageToWebp(file);
      LibraryHub.notify("Đã chọn và nén ảnh minh họa mới.");
    } catch (err) {
      editCompressedDataUri = "";
      if (editError) {
        editError.textContent = err.message || "Không thể xử lý ảnh.";
        editError.hidden = false;
      }
    }
  });

  editForm?.addEventListener("submit", async (e) => {
    e.preventDefault();
    if (editError) editError.hidden = true;
    const saveBtn = document.querySelector("#blog-edit-save-btn");
    if (!saveBtn || saveBtn.disabled) return;
    const origLabel = saveBtn.textContent;
    saveBtn.disabled = true;
    saveBtn.textContent = "Đang lưu…";

    const fd = new FormData(editForm);
    const rawBookId = String(fd.get("bookId") || "").trim();
    const payload = {
      title: String(fd.get("title") || "").trim(),
      topic: String(fd.get("topic") || "Thảo luận").trim(),
      content: String(fd.get("content") || "").trim(),
      bookId: rawBookId ? Number(rawBookId) : null,
      imageUrl: editCompressedDataUri ? null : (String(fd.get("imageUrl") || "").trim() || null),
      imageDataUri: editCompressedDataUri || null,
      clearImage: fd.get("clearImage") === "true"
    };

    try {
      await LibraryHub.request(`/api/v1/blog/posts/${postId}`, {
        method: "PUT",
        body: JSON.stringify(payload)
      });
      editDialog?.close();
      LibraryHub.notify("Đã cập nhật bài viết Blog.");
      LibraryHub.reload({ preserveScroll: true });
    } catch (err) {
      saveBtn.disabled = false;
      saveBtn.textContent = origLabel;
      if (editError) {
        editError.textContent = err.message || "Không thể cập nhật bài viết.";
        editError.hidden = false;
      }
    }
  });

  // Real Delete Post with LibraryHub.askConfirmation modal
  deletePostBtn?.addEventListener("click", async () => {
    const confirmed = window.LibraryHub?.askConfirmation
      ? await LibraryHub.askConfirmation({
          title: "Xóa bài viết & phòng thảo luận",
          message: "Bài viết cùng toàn bộ đoạn chat trong phòng này sẽ bị ẩn khỏi trang Blog. Bạn có chắc muốn xóa?",
          confirmText: "Xóa bài viết",
          danger: true
        })
      : window.confirm("Bạn có chắc muốn xóa bài viết và phòng thảo luận này không?");
    if (!confirmed || deletePostBtn.disabled) return;

    deletePostBtn.disabled = true;
    deletePostBtn.textContent = "Đang xóa…";
    try {
      await LibraryHub.request(`/api/v1/blog/posts/${postId}`, { method: "DELETE" });
      window.__LH_SPA_CLEAR_CACHE__?.();
      LibraryHub.notify("Đã xóa bài viết Blog.");
      LibraryHub.navigate("/blog", { bypassCache: true });
    } catch (err) {
      deletePostBtn.disabled = false;
      deletePostBtn.textContent = "Xóa bài";
      showNotice(err.message || "Không thể xóa bài viết.", true);
    }
  });

  // ===== 3. Chat Room Interactions & SignalR =====
  const formatTime = (iso) => {
    try {
      const d = new Date(iso);
      const pad = (n) => String(n).padStart(2, "0");
      return `${pad(d.getHours())}:${pad(d.getMinutes())} ${pad(d.getDate())}/${pad(d.getMonth() + 1)}`;
    } catch {
      return "Vừa xong";
    }
  };

  const scrollChatToBottom = (force = false) => {
    if (!chatList) return;
    const distance = chatList.scrollHeight - chatList.scrollTop - chatList.clientHeight;
    if (force || distance < 140) {
      chatList.scrollTop = chatList.scrollHeight;
    }
  };

  const clearReply = () => {
    if (replyToIdInput) replyToIdInput.value = "";
    if (replyBar) replyBar.hidden = true;
  };

  const setReply = (id, author, preview) => {
    if (!isAuth || !replyToIdInput || !replyBar) return;
    replyToIdInput.value = String(id);
    if (replyAuthorEl) replyAuthorEl.textContent = author || "Thành viên";
    if (replyPreviewEl) {
      const flat = String(preview || "").replace(/\s+/g, " ").trim();
      replyPreviewEl.textContent = flat.length > 90 ? `${flat.slice(0, 89)}…` : flat;
    }
    replyBar.hidden = false;
    chatInput?.focus();
  };

  replyCancelBtn?.addEventListener("click", clearReply);

  const appendChatMessage = (item) => {
    if (!chatList || !item || !item.id) return;
    if (chatList.querySelector(`[data-msg-id="${item.id}"]`)) return;
    document.querySelector("#blog-chat-empty")?.remove();

    const senderId = String(item.senderAccountId || "").toLowerCase();
    const isMine = Boolean(currentAccountId && senderId === currentAccountId);
    const canDeleteMsg = canManage || isMine;

    const wrap = document.createElement("div");
    wrap.className = `blog-msg${isMine ? " is-mine" : ""}`;
    wrap.dataset.msgId = String(item.id);
    wrap.dataset.author = item.senderDisplayName || "";

    const head = document.createElement("div");
    head.className = "blog-msg-head";
    const strong = document.createElement("strong");
    strong.textContent = item.senderDisplayName || "Thành viên";
    const badge = document.createElement("span");
    badge.className = `blog-role-badge ${roleBadgeClass(item.senderRoleLabel)}`;
    badge.textContent = item.senderRoleLabel || "Độc giả";
    const time = document.createElement("time");
    time.dateTime = item.createdAt || new Date().toISOString();
    time.textContent = formatTime(item.createdAt || new Date().toISOString());
    head.append(strong, badge, time);
    wrap.append(head);

    if (item.replyToPreview) {
      const quote = document.createElement("div");
      quote.className = "blog-msg-quote";
      const qStrong = document.createElement("strong");
      qStrong.textContent = `Trả lời ${item.replyToAuthorName || "Thành viên"}`;
      const qSpan = document.createElement("span");
      qSpan.textContent = item.replyToPreview;
      quote.append(qStrong, qSpan);
      wrap.append(quote);
    }

    const body = document.createElement("p");
    body.className = "blog-msg-text";
    body.textContent = item.content || "";
    wrap.append(body);

    const actions = document.createElement("div");
    actions.className = "blog-msg-actions";
    if (isAuth) {
      const replyBtn = document.createElement("button");
      replyBtn.type = "button";
      replyBtn.className = "blog-msg-action-btn js-blog-reply";
      replyBtn.dataset.replyId = String(item.id);
      replyBtn.dataset.replyAuthor = item.senderDisplayName || "";
      replyBtn.dataset.replyPreview = item.content || "";
      replyBtn.textContent = "Trả lời";
      actions.append(replyBtn);
    }
    if (canDeleteMsg) {
      const delBtn = document.createElement("button");
      delBtn.type = "button";
      delBtn.className = "blog-msg-action-btn is-danger js-blog-delete-msg";
      delBtn.dataset.msgId = String(item.id);
      delBtn.textContent = "Xóa";
      actions.append(delBtn);
    }
    if (actions.childElementCount > 0) wrap.append(actions);

    chatList.append(wrap);
    if (typeof item.messageCount === "number" && messageCountEl) {
      messageCountEl.textContent = String(item.messageCount);
    }
    scrollChatToBottom(isMine);
  };

  chatList?.addEventListener("click", async (e) => {
    const replyBtn = e.target.closest?.(".js-blog-reply");
    if (replyBtn) {
      setReply(replyBtn.dataset.replyId, replyBtn.dataset.replyAuthor, replyBtn.dataset.replyPreview);
      return;
    }

    const delBtn = e.target.closest?.(".js-blog-delete-msg");
    if (delBtn) {
      const msgId = Number(delBtn.dataset.msgId || 0);
      if (!msgId || delBtn.disabled) return;
      delBtn.disabled = true;
      try {
        const res = await LibraryHub.request(`/api/v1/blog/posts/${postId}/messages/${msgId}`, {
          method: "DELETE"
        });
        chatList.querySelector(`[data-msg-id="${msgId}"]`)?.remove();
        if (typeof res?.messageCount === "number" && messageCountEl) {
          messageCountEl.textContent = String(res.messageCount);
        }
        LibraryHub.notify("Đã xóa tin nhắn.");
      } catch (err) {
        delBtn.disabled = false;
        showNotice(err.message || "Không thể xóa tin nhắn.", true);
      }
    }
  });

  chatInput?.addEventListener("keydown", (e) => {
    if (e.key === "Enter" && !e.shiftKey) {
      e.preventDefault();
      chatForm?.requestSubmit ? chatForm.requestSubmit() : chatForm?.submit();
    }
  });

  chatForm?.addEventListener("submit", async (e) => {
    e.preventDefault();
    const content = (chatInput?.value || "").trim();
    if (!content) return;
    const sendBtn = document.querySelector("#blog-chat-send");
    if (!sendBtn || sendBtn.disabled) return;
    sendBtn.disabled = true;
    sendBtn.textContent = "Đang gửi…";

    const replyIdVal = Number(replyToIdInput?.value || 0);
    try {
      const dto = await LibraryHub.request(`/api/v1/blog/posts/${postId}/messages`, {
        method: "POST",
        body: JSON.stringify({
          content,
          replyToMessageId: replyIdVal > 0 ? replyIdVal : null
        })
      });
      if (chatInput) chatInput.value = "";
      clearReply();
      appendChatMessage(dto);
    } catch (err) {
      showNotice(err.message || "Không thể gửi tin nhắn lúc này.", true);
    } finally {
      sendBtn.disabled = false;
      sendBtn.textContent = "Gửi";
      chatInput?.focus();
    }
  });

  scrollChatToBottom(true);
  if (typeof window.SignalRLite === "function") {
    let waitForOpen = null;
    const connection = new window.SignalRLite("/hubs/blog", (target, args) => {
      const evt = String(target || "").toLowerCase();
      const data = args?.[0];
      if (!data) return;
      if (evt === "message") {
        appendChatMessage(data);
      } else if (evt === "messagedeleted") {
        chatList?.querySelector(`[data-msg-id="${data.id}"]`)?.remove();
        if (typeof data.messageCount === "number" && messageCountEl) {
          messageCountEl.textContent = String(data.messageCount);
        }
      } else if (evt === "presence") {
        if (onlineCountEl && typeof data.onlineCount === "number") {
          onlineCountEl.textContent = `${data.onlineCount} đang xem`;
        }
      } else if (evt === "postupdated") {
        const likeCountEl = document.querySelector("#blog-like-count");
        if (typeof data.likeCount === "number" && likeCountEl) {
          likeCountEl.textContent = String(data.likeCount);
        }
        if (Array.isArray(data.recentLikers)) {
          const isLikedNow = likeBtn?.dataset.liked === "true";
          renderDetailLikeBreakdown(data.likeCount ?? 0, isLikedNow, data.recentLikers);
        }
        if (typeof data.isPinned === "boolean") {
          if (pinnedBadge) pinnedBadge.hidden = !data.isPinned;
          if (pinBtn) {
            pinBtn.dataset.pinned = String(data.isPinned);
            pinBtn.textContent = data.isPinned ? "Bỏ ghim" : "Ghim bài";
          }
        }
        if (typeof data.isChatLocked === "boolean") {
          applyLockState(data.isChatLocked);
        }
      } else if (evt === "postdeleted") {
        showNotice("Bài viết này vừa được xóa bởi chủ bài viết hoặc thủ thư.", true);
        setTimeout(() => LibraryHub.navigate("/blog", { bypassCache: true }), 1200);
      }
    });

    connection.start().then(() => {
      const deadline = Date.now() + 10_000;
      waitForOpen = setInterval(() => {
        if (connection.socket?.readyState === WebSocket.OPEN) {
          clearInterval(waitForOpen);
          connection.invoke("JoinPost", [postId]);
        } else if (Date.now() >= deadline || connection.socket?.readyState === WebSocket.CLOSED) {
          clearInterval(waitForOpen);
        }
      }, 50);
    }).catch(() => {});

    window.LibraryHub?.onCleanup?.(() => {
      if (waitForOpen) clearInterval(waitForOpen);
      try { connection.invoke("LeavePost", [postId]); } catch {}
      connection.stop();
    });
  }
})();
