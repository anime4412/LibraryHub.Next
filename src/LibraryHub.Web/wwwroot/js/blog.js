(() => {
  // ===== 1. Blog Index: Create Post Modal & WebP Image Compression =====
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
    if (!LibraryHub.setBusy(submitBtn, true, "Đang tạo phòng…")) return;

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
      LibraryHub.setBusy(submitBtn, false);
      if (composeError) {
        composeError.textContent = err.message || "Không thể đăng bài lúc này.";
        composeError.hidden = false;
      }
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
  const likeCountEl = document.querySelector("#blog-like-count");
  const pinBtn = document.querySelector("#blog-pin-btn");
  const lockBtn = document.querySelector("#blog-lock-btn");
  const deletePostBtn = document.querySelector("#blog-delete-post-btn");
  const pinnedBadge = document.querySelector("#blog-pinned-badge");
  const lockedBadge = document.querySelector("#blog-locked-badge");
  const lockedNotice = document.querySelector("#blog-chat-locked-notice");

  const showNotice = (text, isError = false) => {
    if (window.LibraryHub?.message && detailMessageEl) {
      LibraryHub.message(detailMessageEl, text, isError);
    }
  };

  const roleBadgeClass = (role) => {
    if (role === "Quản trị viên") return "is-admin";
    if (role === "Thủ thư") return "is-staff";
    return "is-reader";
  };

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

  // Delegate reply & delete message actions
  chatList?.addEventListener("click", async (e) => {
    const replyBtn = e.target.closest?.(".js-blog-reply");
    if (replyBtn) {
      setReply(replyBtn.dataset.replyId, replyBtn.dataset.replyAuthor, replyBtn.dataset.replyPreview);
      return;
    }

    const delBtn = e.target.closest?.(".js-blog-delete-msg");
    if (delBtn) {
      const msgId = Number(delBtn.dataset.msgId || 0);
      if (!msgId) return;
      delBtn.disabled = true;
      try {
        const res = await LibraryHub.request(`/api/v1/blog/posts/${postId}/messages/${msgId}`, {
          method: "DELETE"
        });
        chatList.querySelector(`[data-msg-id="${msgId}"]`)?.remove();
        if (typeof res?.messageCount === "number" && messageCountEl) {
          messageCountEl.textContent = String(res.messageCount);
        }
      } catch (err) {
        delBtn.disabled = false;
        showNotice(err.message || "Không thể xóa tin nhắn.", true);
      }
    }
  });

  // Send message (Enter to send, Shift+Enter for newline)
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
    if (!LibraryHub.setBusy(sendBtn, true, "Đang gửi…")) return;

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
      LibraryHub.setBusy(sendBtn, false);
      chatInput?.focus();
    }
  });

  // Post actions: Like, Pin, Lock Chat, Delete
  likeBtn?.addEventListener("click", async () => {
    if (likeBtn.dataset.requireLogin === "true") {
      LibraryHub.navigate(`/login?returnUrl=/blog/${postId}`);
      return;
    }
    if (!LibraryHub.setBusy(likeBtn, true)) return;
    try {
      const res = await LibraryHub.request(`/api/v1/blog/posts/${postId}/like`, { method: "POST" });
      if (likeCountEl) likeCountEl.textContent = String(res.likeCount);
      likeBtn.dataset.liked = String(Boolean(res.liked));
      likeBtn.classList.toggle("button-secondary", !res.liked);
    } catch (err) {
      showNotice(err.message || "Không thể cập nhật lượt thích.", true);
    } finally {
      LibraryHub.setBusy(likeBtn, false);
    }
  });

  pinBtn?.addEventListener("click", async () => {
    if (!LibraryHub.setBusy(pinBtn, true)) return;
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
      LibraryHub.setBusy(pinBtn, false);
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

  lockBtn?.addEventListener("click", async () => {
    if (!LibraryHub.setBusy(lockBtn, true)) return;
    try {
      const res = await LibraryHub.request(`/api/v1/blog/posts/${postId}/lock-chat`, { method: "POST" });
      applyLockState(Boolean(res.isChatLocked));
      showNotice(res.isChatLocked ? "Đã khóa tin nhắn mới trong phòng thảo luận." : "Đã mở lại phòng thảo luận.");
    } catch (err) {
      showNotice(err.message || "Không thể thay đổi trạng thái phòng chat.", true);
    } finally {
      LibraryHub.setBusy(lockBtn, false);
    }
  });

  deletePostBtn?.addEventListener("click", async () => {
    if (!window.confirm("Bạn có chắc muốn xóa bài viết và phòng thảo luận này không?")) return;
    if (!LibraryHub.setBusy(deletePostBtn, true, "Đang xóa…")) return;
    try {
      await LibraryHub.request(`/api/v1/blog/posts/${postId}`, { method: "DELETE" });
      window.__LH_SPA_CLEAR_CACHE__?.();
      LibraryHub.navigate("/blog", { bypassCache: true });
    } catch (err) {
      LibraryHub.setBusy(deletePostBtn, false);
      showNotice(err.message || "Không thể xóa bài viết.", true);
    }
  });

  // Realtime SignalR connection for isolated post room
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
        if (typeof data.likeCount === "number" && likeCountEl) {
          likeCountEl.textContent = String(data.likeCount);
        }
        if (typeof data.isPinned === "boolean" && pinnedBadge) {
          pinnedBadge.hidden = !data.isPinned;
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
