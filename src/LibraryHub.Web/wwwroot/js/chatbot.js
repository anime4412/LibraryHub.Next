(() => {
  const root = document.querySelector("#lh-chatbot-root");
  if (!root) return;

  const fab = root.querySelector("#lh-chat-fab");
  const panel = root.querySelector("#lh-chat-panel");
  const closeBtn = root.querySelector("#lh-chat-close");
  const resetBtn = root.querySelector("#lh-chat-reset");
  const messagesEl = root.querySelector("#lh-chat-messages");
  const form = root.querySelector("#lh-chat-form");
  const input = root.querySelector("#lh-chat-input");
  const sendBtn = root.querySelector("#lh-chat-send");
  const startersEl = root.querySelector("#lh-chat-starters");

  const STORAGE_KEY = "lh_chatbot_history_v4";
  const ACTION_LABELS = {
    "/": "Trang chủ",
    "/catalog": "Kho sách",
    "/#catalog": "Kho sách",
    "/me": "Tổng quan & uy tín",
    "/me/cart": "Giỏ mượn sách",
    "/me/borrows": "Phiếu mượn của tôi",
    "/me/history": "Lịch sử phiếu mượn",
    "/me/reservations": "Đặt trước",
    "/me/fines": "Khoản phạt",
    "/me/profile": "Hồ sơ cá nhân",
    "/support": "Trung tâm hỗ trợ",
    "/blog": "Blog & Thảo luận",
    "/help": "Blog & Thảo luận",
    "/login": "Đăng nhập ngay"
  };

  let state = loadState();
  let busy = false;
  let activeStreamAbort = null;

  function isReaderUser() {
    return root.dataset.isReader === "true";
  }

  function canBorrowFromChat() {
    return root.dataset.isAuth !== "true" || isReaderUser();
  }

  function loadState() {
    try {
      const raw = sessionStorage.getItem(STORAGE_KEY);
      if (raw) {
        const parsed = JSON.parse(raw);
        if (Array.isArray(parsed.messages)) {
          return {
            open: Boolean(parsed.open),
            supportMode: Boolean(parsed.supportMode),
            messages: parsed.messages.slice(-28)
          };
        }
      }
    } catch {}
    return {
      open: false,
      supportMode: false,
      messages: [
        {
          role: "model",
          text: "Xin chào! Mình là **Trợ lý Thư viện AI**. Bạn có thể trò chuyện tự nhiên để tìm sách theo tâm trạng, hỏi nội dung sách, kiểm tra hạn trả/điểm uy tín của bạn, hoặc bấm **Yêu cầu hỗ trợ** để nhắn trực tiếp nhân viên.",
          books: [],
          actions: ["/catalog", "/blog"],
          followUps: [
            "Tâm trạng hôm nay hơi mệt, gợi ý sách chữa lành",
            "Kho sách có cuốn nào về lập trình đáng đọc?",
            "Điểm uy tín độc giả được tính thế nào?"
          ],
          ai: true
        }
      ]
    };
  }

  function saveState() {
    try {
      const sanitized = state.messages
        .filter((m) => !m.streaming)
        .slice(-28);
      sessionStorage.setItem(STORAGE_KEY, JSON.stringify({
        open: state.open,
        supportMode: state.supportMode,
        messages: sanitized
      }));
    } catch {}
  }

  function escapeHtml(text) {
    return String(text ?? "")
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;")
      .replaceAll('"', "&quot;")
      .replaceAll("'", "&#39;");
  }

  function normalizePlainMath(text) {
    return String(text ?? "")
      .replace(/\$\$([\s\S]*?)\$\$/g, "$1")
      .replace(/\\text\{([^}]*)\}/g, "$1")
      .replace(/\\mathrm\{([^}]*)\}/g, "$1")
      .replace(/\\times\b/g, "×")
      .replace(/\\cdot\b/g, "·")
      .replace(/\\div\b/g, "÷")
      .replace(/\\leq\b|\\le\b/g, "≤")
      .replace(/\\geq\b|\\ge\b/g, "≥")
      .replace(/\\neq\b|\\ne\b/g, "≠")
      .replace(/\\frac\{([^}]*)\}\{([^}]*)\}/g, "($1 / $2)")
      .replace(/\\([(){}[\]%_])/g, "$1");
  }

  function formatInlineMarkdown(escapedLine) {
    return escapedLine
      .replace(/`(\[[^\]`\n]+\]\(\/[a-zA-Z0-9\-_/#?=&.%]*\))`/g, "$1")
      .replace(/\[([^\]]+)\]\((\/[a-zA-Z0-9\-_/#?=&.%]*)\)/g, '<a href="$2" class="lh-chat-inline-link">$1</a>')
      .replace(/`([^`\n]+)`/g, "<code>$1</code>")
      .replace(/\*\*([^*\n]+)\*\*/g, "<strong>$1</strong>")
      .replace(/(^|[\s(])\*([^*\n]+)\*(?=[\s.,!?:;)]|$)/g, "$1<em>$2</em>");
  }

  function formatReplyText(text) {
    const clean = normalizePlainMath(String(text ?? "").replace(/\r\n/g, "\n"));
    if (!clean.trim()) return "";

    const lines = clean.split("\n");
    const html = [];
    let listType = null;
    let paragraphLines = [];

    const flushParagraph = () => {
      if (paragraphLines.length === 0) return;
      html.push(`<p>${paragraphLines.map((l) => formatInlineMarkdown(escapeHtml(l))).join("<br>")}</p>`);
      paragraphLines = [];
    };

    const closeList = () => {
      if (!listType) return;
      html.push(`</${listType}>`);
      listType = null;
    };

    for (const rawLine of lines) {
      const trimmed = rawLine.trim();
      if (!trimmed) {
        flushParagraph();
        closeList();
        continue;
      }

      const headingMatch = trimmed.match(/^#{1,4}\s+(.+)$/);
      if (headingMatch) {
        flushParagraph();
        closeList();
        html.push(`<p><strong>${formatInlineMarkdown(escapeHtml(headingMatch[1]))}</strong></p>`);
        continue;
      }

      const ulMatch = trimmed.match(/^[-*•]\s+(.+)$/);
      if (ulMatch) {
        flushParagraph();
        if (listType !== "ul") {
          closeList();
          listType = "ul";
          html.push("<ul>");
        }
        html.push(`<li>${formatInlineMarkdown(escapeHtml(ulMatch[1]))}</li>`);
        continue;
      }

      const olMatch = trimmed.match(/^\d+\.\s+(.+)$/);
      if (olMatch) {
        flushParagraph();
        if (listType !== "ol") {
          closeList();
          listType = "ol";
          html.push("<ol>");
        }
        html.push(`<li>${formatInlineMarkdown(escapeHtml(olMatch[1]))}</li>`);
        continue;
      }

      closeList();
      paragraphLines.push(rawLine);
    }

    flushParagraph();
    closeList();
    return html.join("");
  }

  function actionLabel(url) {
    if (ACTION_LABELS[url]) return ACTION_LABELS[url];
    if (url.startsWith("/support?ticketId=")) return "Xem phiếu hỗ trợ";
    return url;
  }

  function render() {
    panel.hidden = !state.open;
    fab.setAttribute("aria-expanded", String(state.open));
    root.classList.toggle("is-open", state.open);
    if (input) {
      input.placeholder = state.supportMode
        ? "Nhập nội dung yêu cầu hỗ trợ để gửi nhân viên (gõ 'hủy' để thoát)…"
        : "Hỏi tự nhiên về sách, mượn trả, hạn trả…";
    }

    const lastIdx = state.messages.length - 1;
    const allowBorrowBtn = canBorrowFromChat();

    messagesEl.innerHTML = state.messages.map((msg, idx) => {
      const isUser = msg.role === "user";
      const isStreaming = Boolean(msg.streaming);
      const isWaitingFirstToken = isStreaming && !String(msg.text || "").trim();

      const bubbleContent = isWaitingFirstToken
        ? '<span></span><span></span><span></span>'
        : formatReplyText(msg.text);
      const bubbleClass = isWaitingFirstToken
        ? "lh-chat-bubble is-typing"
        : `lh-chat-bubble${isStreaming ? " is-streaming" : ""}${msg.isError ? " is-error" : ""}`;

      const booksHtml = !isUser && Array.isArray(msg.books) && msg.books.length > 0
        ? `<div class="lh-chat-books">${msg.books.map((b) => `
            <div class="lh-chat-book-row">
              <a class="lh-chat-book" href="/books/${Number(b.id)}">
                ${b.coverImagePath ? `<img src="${escapeHtml(b.coverImagePath)}" alt="" loading="lazy" />` : `<span class="lh-chat-book-ph" aria-hidden="true">S</span>`}
                <span class="lh-chat-book-meta">
                  <strong>${escapeHtml(b.title)}</strong>
                  <span>${escapeHtml(b.author)} · ${Number(b.availableQuantity) > 0 ? `Còn ${Number(b.availableQuantity)} cuốn` : "Tạm hết"}</span>
                </span>
              </a>
              ${allowBorrowBtn && Number(b.availableQuantity) > 0
                ? `<button type="button" class="lh-chat-book-add" data-chat-borrow-id="${Number(b.id)}">+ Giỏ</button>`
                : ""}
            </div>`).join("")}</div>`
        : "";

      const retryHtml = !isUser && msg.retryable && msg.retryQuestion
        ? `<div class="lh-chat-retry-wrap">
            <button type="button" class="lh-chat-retry-btn" data-chat-retry="${idx}">↻ Thử lại</button>
          </div>`
        : "";

      const actionsHtml = !isUser && Array.isArray(msg.actions) && msg.actions.length > 0
        ? `<div class="lh-chat-actions">${msg.actions.map((url) => {
            const safeUrl = url === "/help" ? "/blog" : url;
            return `<a class="lh-chat-action" href="${escapeHtml(safeUrl)}">${escapeHtml(actionLabel(safeUrl))}</a>`;
          }).join("")}</div>`
        : "";

      const followUpsHtml = !isUser && !isStreaming && !state.supportMode && idx === lastIdx && Array.isArray(msg.followUps) && msg.followUps.length > 0
        ? `<div class="lh-chat-followups" aria-label="Gợi ý hỏi tiếp">${msg.followUps.map((prompt) => `
            <button type="button" class="lh-chat-followup-btn" data-chat-followup="${escapeHtml(prompt)}">${escapeHtml(prompt)}</button>`).join("")}</div>`
        : "";

      return `
        <div class="lh-chat-msg ${isUser ? "is-user" : "is-bot"}" data-chat-msg-idx="${idx}">
          <div class="${bubbleClass}"${isWaitingFirstToken ? ' aria-label="Đang trả lời"' : ""}>${bubbleContent}</div>
          ${retryHtml}
          ${booksHtml}
          ${actionsHtml}
          ${followUpsHtml}
        </div>`;
    }).join("");

    if (startersEl) {
      startersEl.querySelectorAll("[data-chat-prompt]").forEach((btn) => {
        btn.hidden = state.messages.length > 2;
      });
      const supportChip = startersEl.querySelector("[data-chat-support]");
      if (supportChip) {
        supportChip.classList.toggle("is-active", state.supportMode);
        supportChip.textContent = state.supportMode ? "Đang gửi hỗ trợ (bấm để hủy)" : "Yêu cầu hỗ trợ";
      }
    }
    messagesEl.scrollTop = messagesEl.scrollHeight;
  }

  function updateStreamingMessageDom(msgIndex, text) {
    const row = messagesEl.querySelector(`[data-chat-msg-idx="${msgIndex}"]`);
    const bubble = row?.querySelector(".lh-chat-bubble");
    if (!bubble) {
      render();
      return;
    }
    bubble.className = "lh-chat-bubble is-streaming";
    bubble.removeAttribute("aria-label");
    bubble.innerHTML = formatReplyText(text);
    messagesEl.scrollTop = messagesEl.scrollHeight;
  }

  async function addBookToBorrowCart(bookId, button) {
    if (!bookId || !window.LibraryHub || button.disabled) return;
    const tokenInput =
      document.querySelector('#lh-chat-antiforgery input[name="__RequestVerificationToken"]')
      || document.querySelector('#catalog-antiforgery input[name="__RequestVerificationToken"]')
      || document.querySelector('input[name="__RequestVerificationToken"]');

    const originalText = button.textContent;
    button.disabled = true;
    button.textContent = "…";
    try {
      const formData = new FormData();
      formData.append("BookId", String(bookId));
      formData.append("ReturnUrl", `${location.pathname}${location.search}${location.hash}`);
      if (tokenInput?.value) formData.append("__RequestVerificationToken", tokenInput.value);

      const item = await window.LibraryHub.request("/borrow-cart/add", { method: "POST", body: formData });
      const res = window.LibraryHubBorrowCart
        ? window.LibraryHubBorrowCart.add(item)
        : { message: `Đã thêm “${item.title || "sách"}” vào giỏ mượn.`, error: false };
      window.LibraryHub.notify(res.message, res.error);
      button.textContent = "✓ Đã thêm";
      button.classList.add("is-added");
      setTimeout(() => {
        if (!button.isConnected) return;
        button.textContent = originalText;
        button.classList.remove("is-added");
        button.disabled = false;
      }, 1800);
    } catch (error) {
      button.textContent = originalText;
      button.disabled = false;
      if (!error.authenticationRedirected) {
        window.LibraryHub.notify(error.message || "Không thể thêm sách vào giỏ mượn.", true);
      }
    }
  }

  function startSupportFlow() {
    state.open = true;
    if (state.supportMode) {
      state.supportMode = false;
      state.messages.push({
        role: "model",
        text: "Đã hủy chế độ gửi yêu cầu hỗ trợ. Bạn có thể tiếp tục hỏi trợ lý AI bất kỳ câu hỏi nào.",
        books: [],
        actions: [],
        followUps: []
      });
      saveState();
      render();
      input?.focus();
      return;
    }

    state.messages.push({ role: "user", text: "Yêu cầu hỗ trợ" });
    if (!isReaderUser()) {
      state.messages.push({
        role: "model",
        text: "Để gửi yêu cầu hỗ trợ trực tiếp về cho nhân viên thư viện, vui lòng đăng nhập bằng tài khoản **Độc giả** trước nhé.",
        books: [],
        actions: ["/login"],
        followUps: []
      });
    } else {
      state.supportMode = true;
      state.messages.push({
        role: "model",
        text: "**Yêu cầu hỗ trợ của bạn là gì?**\nHãy nhập chi tiết vấn đề bạn cần thư viện hỗ trợ (VD: mượn trả, gia hạn, tiền phạt, tìm sách…), mình sẽ gửi thông báo trực tiếp tới nhân viên ngay.",
        books: [],
        actions: [],
        followUps: []
      });
    }
    saveState();
    render();
    input?.focus();
  }

  async function submitSupportRequest(clean) {
    if (clean.toLowerCase() === "hủy" || clean.toLowerCase() === "huy") {
      state.supportMode = false;
      state.messages.push({ role: "user", text: clean });
      state.messages.push({ role: "model", text: "Đã hủy gửi yêu cầu hỗ trợ.", books: [], actions: [], followUps: [] });
      saveState();
      render();
      return;
    }

    state.messages.push({ role: "user", text: clean });
    state.open = true;
    busy = true;
    input.value = "";
    sendBtn.disabled = true;
    saveState();
    render();

    const shortSubject = clean.length > 72 ? `Hỗ trợ: ${clean.slice(0, 72)}…` : `Hỗ trợ: ${clean}`;
    try {
      const resp = await fetch("/api/v1/support/tickets", {
        method: "POST",
        credentials: "same-origin",
        headers: {
          "Content-Type": "application/json",
          "X-LibraryHub-Request": "XMLHttpRequest"
        },
        body: JSON.stringify({ subject: shortSubject, message: clean })
      });
      if (!resp.ok) {
        const err = await resp.json().catch(() => ({}));
        throw new Error(err.detail || err.title || `HTTP ${resp.status}`);
      }
      const ticket = await resp.json();
      state.supportMode = false;
      state.messages.push({
        role: "model",
        text: `Đã gửi yêu cầu hỗ trợ thành công (**Mã: ${ticket.code}**)!\nNhân viên thư viện đã nhận được thông báo về nội dung của bạn và sẽ phản hồi sớm nhất.`,
        books: [],
        actions: [`/support?ticketId=${ticket.id}`, "/support"],
        followUps: []
      });
    } catch (error) {
      state.messages.push({
        role: "model",
        text: `Không thể gửi yêu cầu hỗ trợ lúc này (${error.message}). Bạn có thể thử lại hoặc mở trang Trung tâm hỗ trợ.`,
        books: [],
        actions: ["/support"],
        followUps: []
      });
    } finally {
      busy = false;
      sendBtn.disabled = false;
      saveState();
      render();
      input?.focus();
    }
  }

  function applySseBlock(rawBlock, botIndex, botMsg, question) {
    let eventName = "message";
    const dataLines = [];
    for (const line of rawBlock.split(/\r?\n/)) {
      if (!line) continue;
      if (line.startsWith("event:")) eventName = line.slice(6).trim();
      else if (line.startsWith("data:")) dataLines.push(line.slice(5).trim());
    }
    if (dataLines.length === 0) return false;

    let payload;
    try {
      payload = JSON.parse(dataLines.join("\n"));
    } catch {
      return false;
    }

    if (eventName === "delta" && payload?.text) {
      botMsg.text = `${botMsg.text || ""}${payload.text}`;
      updateStreamingMessageDom(botIndex, botMsg.text);
      return false;
    }

    if (eventName === "done" && payload?.reply) {
      const reply = payload.reply;
      botMsg.text = reply.answer || botMsg.text || "Mình chưa nhận được nội dung phản hồi rõ ràng.";
      botMsg.books = Array.isArray(reply.books) ? reply.books : [];
      botMsg.actions = Array.isArray(reply.suggestedActions) ? reply.suggestedActions : [];
      botMsg.followUps = Array.isArray(reply.followUps) ? reply.followUps : [];
      botMsg.ai = Boolean(reply.poweredByAi);
      botMsg.streaming = false;
      botMsg.isError = Boolean(reply.isError);
      botMsg.retryable = Boolean(reply.retryable);
      botMsg.retryQuestion = reply.retryable ? question : null;
      return true;
    }

    if (eventName === "error") {
      const reply = payload?.reply;
      botMsg.text = reply?.answer || "Trợ lý AI Gemini hiện đang tạm bận hoặc gián đoạn kết nối. Bạn hãy thử lại sau vài giây nhé.";
      botMsg.books = Array.isArray(reply?.books) ? reply.books : [];
      botMsg.actions = Array.isArray(reply?.suggestedActions) ? reply.suggestedActions : ["/support", "/catalog"];
      botMsg.followUps = [];
      botMsg.ai = false;
      botMsg.streaming = false;
      botMsg.isError = true;
      botMsg.retryable = true;
      botMsg.retryQuestion = question;
      return true;
    }

    return false;
  }

  async function ask(questionText) {
    const clean = String(questionText || "").trim();
    if (!clean || busy) return;

    if (state.supportMode) {
      await submitSupportRequest(clean);
      return;
    }

    const lower = clean.toLowerCase();
    if (lower === "yêu cầu hỗ trợ" || lower === "yeu cau ho tro" || lower === "cần hỗ trợ nhân viên") {
      startSupportFlow();
      return;
    }

    const history = state.messages
      .filter((m) => (m.role === "user" || m.role === "model") && !m.isError && !m.streaming && m.text)
      .slice(-14)
      .map((m) => ({ role: m.role, text: m.text }));

    state.messages.push({ role: "user", text: clean });
    const botMsg = {
      role: "model",
      text: "",
      books: [],
      actions: [],
      followUps: [],
      streaming: true,
      ai: true
    };
    const botIndex = state.messages.push(botMsg) - 1;

    state.open = true;
    busy = true;
    input.value = "";
    sendBtn.disabled = true;
    render();

    const currentBookId = Number(document.querySelector(".book-detail")?.dataset.bookId) || null;
    activeStreamAbort?.abort();
    const controller = new AbortController();
    activeStreamAbort = controller;

    try {
      const resp = await fetch("/api/v1/help/chat/stream", {
        method: "POST",
        credentials: "same-origin",
        signal: controller.signal,
        headers: {
          "Content-Type": "application/json",
          "X-LibraryHub-Request": "XMLHttpRequest"
        },
        body: JSON.stringify({ question: clean, history, currentBookId })
      });

      if (!resp.ok || !resp.body) {
        throw new Error(`HTTP ${resp.status}`);
      }

      const reader = resp.body.getReader();
      const decoder = new TextDecoder("utf-8");
      let buffer = "";
      let finished = false;

      while (true) {
        const { value, done } = await reader.read();
        if (done) break;
        buffer = `${buffer}${decoder.decode(value, { stream: true })}`.replaceAll("\r\n", "\n");

        let boundary;
        while ((boundary = buffer.indexOf("\n\n")) !== -1) {
          const block = buffer.slice(0, boundary);
          buffer = buffer.slice(boundary + 2);
          if (block.trim() && applySseBlock(block, botIndex, botMsg, clean)) {
            finished = true;
          }
        }
      }

      buffer = `${buffer}${decoder.decode()}`.replaceAll("\r\n", "\n");
      if (buffer.trim()) {
        if (applySseBlock(buffer, botIndex, botMsg, clean)) {
          finished = true;
        }
      }

      if (!finished) {
        if (String(botMsg.text || "").trim()) {
          botMsg.streaming = false;
        } else {
          throw new Error("Empty stream");
        }
      }
    } catch (error) {
      if (error?.name === "AbortError") return;
      botMsg.text = "Trợ lý AI Gemini hiện đang tạm quá tải hoặc mất kết nối. Bạn có thể bấm **Thử lại** ngay hoặc gửi **Yêu cầu hỗ trợ** cho nhân viên.";
      botMsg.books = [];
      botMsg.actions = ["/support", "/catalog"];
      botMsg.followUps = [];
      botMsg.ai = false;
      botMsg.streaming = false;
      botMsg.isError = true;
      botMsg.retryable = true;
      botMsg.retryQuestion = clean;
    } finally {
      if (activeStreamAbort === controller) activeStreamAbort = null;
      busy = false;
      sendBtn.disabled = false;
      saveState();
      render();
      input?.focus();
    }
  }

  messagesEl?.addEventListener("click", (event) => {
    const borrowBtn = event.target.closest("[data-chat-borrow-id]");
    if (borrowBtn) {
      addBookToBorrowCart(Number(borrowBtn.dataset.chatBorrowId), borrowBtn);
      return;
    }

    const followUpBtn = event.target.closest("[data-chat-followup]");
    if (followUpBtn) {
      ask(followUpBtn.dataset.chatFollowup || followUpBtn.textContent || "");
      return;
    }

    const retryBtn = event.target.closest("[data-chat-retry]");
    if (retryBtn && !busy) {
      const idx = Number(retryBtn.dataset.chatRetry);
      const errMsg = state.messages[idx];
      const q = errMsg?.retryQuestion;
      if (!q) return;
      if (idx > 0 && state.messages[idx - 1]?.role === "user" && state.messages[idx - 1]?.text === q) {
        state.messages.splice(idx - 1, 2);
      } else {
        state.messages.splice(idx, 1);
      }
      saveState();
      ask(q);
    }
  });

  fab?.addEventListener("click", () => {
    state.open = !state.open;
    saveState();
    render();
    if (state.open) input?.focus();
  });

  closeBtn?.addEventListener("click", () => {
    state.open = false;
    saveState();
    render();
  });

  resetBtn?.addEventListener("click", () => {
    activeStreamAbort?.abort();
    busy = false;
    if (sendBtn) sendBtn.disabled = false;
    sessionStorage.removeItem(STORAGE_KEY);
    state = loadState();
    state.open = true;
    saveState();
    render();
    input?.focus();
  });

  startersEl?.querySelector("[data-chat-support]")?.addEventListener("click", startSupportFlow);
  startersEl?.querySelectorAll("[data-chat-prompt]").forEach((btn) => {
    btn.addEventListener("click", () => ask(btn.dataset.chatPrompt || btn.textContent || ""));
  });

  form?.addEventListener("submit", (e) => {
    e.preventDefault();
    ask(input?.value || "");
  });

  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && state.open) {
      state.open = false;
      saveState();
      render();
    }
  });

  render();
})();
