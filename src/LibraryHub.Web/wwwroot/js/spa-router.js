(() => {
  if ("scrollRestoration" in history) {
    try { history.scrollRestoration = "manual"; } catch { /* ignore */ }
  }
  const PREFETCH_TTL_MS = 15_000;
  const MAX_PREFETCH = 12;
  const prefetchCache = new Map();
  const scriptSourceCache = new Map();
  let activeController = null;
  let hoverTimer = null;

  const EXCLUDED_PREFIXES = [
    "/api/",
    "/qr/",
    "/uploads/",
    "/webhooks/",
    "/hubs/",
    "/logout",
    "/external-login",
    "/signin-",
    "/confirm-email",
    "/health"
  ];

  const clearPrefetchCache = () => prefetchCache.clear();
  window.__LH_SPA_CLEAR_CACHE__ = clearPrefetchCache;

  const normalizeKey = (url) => `${url.pathname}${url.search}`;

  const isEligibleUrl = (url) => {
    if (!url || url.origin !== location.origin) return false;
    const p = url.pathname.toLowerCase();
    if (p.endsWith("/print") || p.endsWith("/export")) return false;
    if (EXCLUDED_PREFIXES.some((prefix) => p.startsWith(prefix))) return false;
    return true;
  };

  const getCachedPage = (key) => {
    if (String(key || "").toLowerCase().startsWith("/blog")) return null;
    const entry = prefetchCache.get(key);
    if (!entry) return null;
    if (Date.now() - entry.ts > PREFETCH_TTL_MS) {
      prefetchCache.delete(key);
      return null;
    }
    return entry;
  };

  const setCachedPage = (key, entry) => {
    if (prefetchCache.size >= MAX_PREFETCH) {
      const oldestKey = prefetchCache.keys().next().value;
      if (oldestKey) prefetchCache.delete(oldestKey);
    }
    prefetchCache.set(key, { ...entry, ts: Date.now() });
  };

  const scrollToHash = (hash) => {
    if (!hash || hash.length <= 1) return false;
    let id = hash.slice(1);
    try { id = decodeURIComponent(id); } catch { /* ignore */ }
    const target = document.getElementById(id) || document.querySelector(`[name="${CSS.escape(id)}"]`);
    if (!target) return false;
    const lenis = window.__LIBRARYHUB_LENIS__;
    if (lenis && !document.querySelector(".admin-shell")) {
      lenis.scrollTo(target, { offset: -76 });
    } else {
      target.scrollIntoView({ behavior: "smooth", block: "start" });
    }
    return true;
  };

  const updateActiveNav = (pathname) => {
    const p = pathname.toLowerCase();
    document.querySelectorAll("#main-navigation a[href]").forEach((a) => {
      const href = a.getAttribute("href") || "";
      if (href.includes("#")) {
        a.classList.remove("active");
        return;
      }
      let active = false;
      if (href === "/") active = p === "/";
      else if (href === "/catalog") active = p.startsWith("/catalog") || p === "/books";
      else active = p.startsWith(href.toLowerCase());
      a.classList.toggle("active", active);
    });
  };

  const syncQuickLoginReturnUrls = (finalUrl) => {
    const p = finalUrl.pathname.toLowerCase();
    const readerReturn = p === "/" || p.startsWith("/login") || p.startsWith("/register")
      ? (finalUrl.searchParams.get("returnUrl") || "")
      : `${finalUrl.pathname}${finalUrl.search}`;
    document.querySelectorAll('.quick-login-item-form[data-role-scope="reader"] input[name="ReturnUrl"]').forEach((input) => {
      input.value = readerReturn;
    });
  };

  const syncChatbot = async (nextDoc) => {
    const nextChat = nextDoc.querySelector("#lh-chatbot-root");
    const currentChat = document.querySelector("#lh-chatbot-root");

    if (!nextChat) {
      if (currentChat) {
        const panel = currentChat.querySelector("#lh-chat-panel");
        const fab = currentChat.querySelector("#lh-chat-fab");
        if (panel) panel.hidden = true;
        fab?.setAttribute("aria-expanded", "false");
        currentChat.hidden = true;
      }
      return;
    }

    if (currentChat) {
      currentChat.hidden = false;
      if (nextChat.dataset.isAuth) currentChat.dataset.isAuth = nextChat.dataset.isAuth;
      if (nextChat.dataset.isReader) currentChat.dataset.isReader = nextChat.dataset.isReader;
      return;
    }

    const imported = document.importNode(nextChat, true);
    document.body.append(imported);
    const nextChatbotScript = nextDoc.querySelector('script[src*="/js/chatbot.js"]');
    const scriptUrl = nextChatbotScript?.getAttribute("src") || "/js/chatbot.js";
    try {
      await runClassicScript(scriptUrl);
    } catch { /* ignore */ }
  };

  const loadGlobalOnceScript = (src) =>
    new Promise((resolve, reject) => {
      const s = document.createElement("script");
      s.src = src;
      s.onload = () => resolve();
      s.onerror = () => reject(new Error(`Failed loading ${src}`));
      document.head.append(s);
    });

  const runClassicScript = async (srcOrInline, isInline = false) => {
    let code = srcOrInline;
    if (!isInline) {
      const abs = new URL(srcOrInline, location.origin).href;
      if (scriptSourceCache.has(abs)) {
        code = scriptSourceCache.get(abs);
      } else {
        const res = await fetch(abs, { credentials: "same-origin" });
        if (!res.ok) throw new Error(`Script load failed (${res.status})`);
        code = await res.text();
        scriptSourceCache.set(abs, code);
      }
    }
    if (!code || !code.trim()) return;
    // Execute inside function scope so page-level const/let declarations never collide across SPA navigations
    const fn = new Function(code);
    fn();
  };

  const collectAndRunScripts = async (nextMain, nextDoc) => {
    const scriptNodes = [
      ...nextMain.querySelectorAll("script"),
      ...(nextDoc.querySelector("#spa-page-scripts")?.querySelectorAll("script") || [])
    ];

    for (const node of scriptNodes) {
      const type = (node.getAttribute("type") || "").trim().toLowerCase();
      if (type === "application/json") continue;

      const src = node.getAttribute("src");
      if (type === "module") {
        if (src && src.includes("catalog-effects.js")) {
          if (typeof window.__LH_INIT_CATALOG_EFFECTS__ === "function") {
            window.__LH_INIT_CATALOG_EFFECTS__();
          } else {
            await import(new URL(src, location.origin).href);
          }
        } else if (src) {
          await import(new URL(src, location.origin).href);
        }
        continue;
      }

      if (src) {
        if (src.includes("jsqr")) {
          if (!window.jsQR) await loadGlobalOnceScript(src);
          continue;
        }
        if (src.includes("signalr-lite.js")) {
          if (!window.SignalRLite) await loadGlobalOnceScript(src);
          continue;
        }
        if (src.includes("borrow-cart.js")) {
          if (!window.LibraryHubBorrowCart) await loadGlobalOnceScript(src);
          continue;
        }
        await runClassicScript(src, false);
      } else if (node.textContent && node.textContent.trim()) {
        await runClassicScript(node.textContent, true);
      }
    }
  };

  const animatePane = (target) => {
    if (!target || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    target.classList.remove("spa-pane-enter");
    void target.offsetWidth;
    target.classList.add("spa-pane-enter");
    target.addEventListener("animationend", () => target.classList.remove("spa-pane-enter"), { once: true });
  };

  const closeOpenOverlays = () => {
    document.querySelectorAll("dialog[open]").forEach((dlg) => {
      try { dlg.close(); } catch { /* ignore */ }
    });
    const nav = document.querySelector("#main-navigation");
    const toggle = document.querySelector("#menu-toggle");
    if (nav?.classList.contains("open")) {
      nav.classList.remove("open");
      toggle?.setAttribute("aria-expanded", "false");
    }
    const quickMenu = document.querySelector("#quick-login-menu");
    const quickToggle = document.querySelector("#quick-login-toggle");
    if (quickMenu && !quickMenu.hidden) {
      quickMenu.hidden = true;
      quickToggle?.setAttribute("aria-expanded", "false");
    }
  };

  const fetchHtmlDocument = async (urlString, signal) => {
    const response = await fetch(urlString, {
      credentials: "same-origin",
      headers: { "X-Requested-With": "LibraryHubSPA" },
      signal
    });
    const contentType = response.headers.get("content-type") || "";
    if (!contentType.includes("text/html")) {
      return { fallback: true, finalUrl: response.url || urlString };
    }
    const html = await response.text();
    return {
      fallback: false,
      html,
      finalUrl: response.url || urlString,
      status: response.status
    };
  };

  const prefetchUrl = (href) => {
    let url;
    try { url = new URL(href, location.origin); } catch { return; }
    if (!isEligibleUrl(url)) return;
    if (url.pathname.toLowerCase().startsWith("/blog")) return;
    const key = normalizeKey(url);
    if (key === `${location.pathname}${location.search}` || getCachedPage(key)) return;
    fetch(url.href, {
      credentials: "same-origin",
      headers: { "X-Requested-With": "LibraryHubSPA" }
    })
      .then(async (res) => {
        if (!res.ok) return;
        const ct = res.headers.get("content-type") || "";
        if (!ct.includes("text/html")) return;
        const html = await res.text();
        setCachedPage(key, { html, finalUrl: res.url || url.href });
      })
      .catch(() => {});
  };

  const navigate = async (targetHref, options = {}) => {
    const {
      replace = false,
      preserveScroll = true,
      fromPopstate = false,
      bypassCache = false
    } = options;

    let targetUrl;
    try {
      targetUrl = new URL(targetHref, location.href);
    } catch {
      location.assign(targetHref);
      return;
    }

    if (!isEligibleUrl(targetUrl)) {
      if (replace) location.replace(targetUrl.href);
      else location.assign(targetUrl.href);
      return;
    }

    // Same-document hash jump
    if (!bypassCache
        && targetUrl.pathname === location.pathname
        && targetUrl.search === location.search
        && targetUrl.hash) {
      closeOpenOverlays();
      if (!fromPopstate && !replace) history.pushState({ spa: true }, "", targetUrl.href);
      scrollToHash(targetUrl.hash);
      return;
    }

    if (activeController) {
      activeController.abort();
      activeController = null;
    }

    const controller = new AbortController();
    activeController = controller;
    window.LibraryHub?.progressStart?.();
    closeOpenOverlays();

    try {
      const key = normalizeKey(targetUrl);
      let fetched = !bypassCache ? getCachedPage(key) : null;
      if (fetched) prefetchCache.delete(key);
      if (!fetched) {
        fetched = await fetchHtmlDocument(targetUrl.href, controller.signal);
      }

      if (controller.signal.aborted) return;
      if (fetched.fallback) {
        location.assign(fetched.finalUrl || targetUrl.href);
        return;
      }

      const finalUrl = new URL(fetched.finalUrl, location.origin);
      const nextDoc = new DOMParser().parseFromString(fetched.html, "text/html");
      const nextMain = nextDoc.querySelector("#spa-main") || nextDoc.querySelector("main");
      const currentMain = document.querySelector("#spa-main") || document.querySelector("main");

      if (!nextMain || !currentMain) {
        location.assign(finalUrl.href);
        return;
      }

      // If authentication status changed (e.g. session expired -> redirected to /login), do a clean full transition
      const curIsAuth = Boolean(document.querySelector(".site-header .user-chip"));
      const nextIsAuth = Boolean(nextDoc.querySelector(".site-header .user-chip"));
      if (curIsAuth !== nextIsAuth) {
        location.assign(finalUrl.href);
        return;
      }

      const prevWindowScroll = window.scrollY;
      const curAdminScroll = document.querySelector(".admin-main")?.scrollTop || 0;
      const curAdminNavScroll = document.querySelector(".admin-nav-scroll")?.scrollTop || 0;
      const wasAdmin = Boolean(currentMain.querySelector(".admin-shell"));
      const wasPortal = Boolean(currentMain.querySelector(".portal-layout"));

      window.LibraryHub?.runCleanups?.();

      // Strip <script> nodes before importing content so browser doesn't double-execute inline tags or skip module init
      const rawScripts = [...nextMain.querySelectorAll("script")].map((s) => s.cloneNode(true));
      nextMain.querySelectorAll("script").forEach((s) => s.remove());

      const nextChildren = [...nextMain.childNodes].map((n) => document.importNode(n, true));
      currentMain.replaceChildren(...nextChildren);

      // Re-attach clean non-script nodes done; restore JSON data islands inside #spa-main (e.g. #admin-analytics-data)
      for (const s of rawScripts) {
        if ((s.getAttribute("type") || "").toLowerCase() === "application/json") {
          currentMain.append(document.importNode(s, true));
        }
      }

      // Create virtual container for inline non-JSON scripts found inside nextMain so collectAndRunScripts executes them cleanly
      const virtualMainScriptsContainer = document.createElement("div");
      for (const s of rawScripts) {
        if ((s.getAttribute("type") || "").toLowerCase() !== "application/json") {
          virtualMainScriptsContainer.append(s);
        }
      }

      if (nextDoc.title) document.title = nextDoc.title;
      updateActiveNav(finalUrl.pathname);
      syncQuickLoginReturnUrls(finalUrl);
      await syncChatbot(nextDoc);

      const isAdminNow = Boolean(currentMain.querySelector(".admin-shell"));
      const isPortalNow = Boolean(currentMain.querySelector(".portal-layout"));
      const sameAdmin = wasAdmin && isAdminNow;
      const samePortal = wasPortal && isPortalNow;

      if (sameAdmin) {
        const nextNavScroll = currentMain.querySelector(".admin-nav-scroll");
        if (nextNavScroll) nextNavScroll.scrollTop = curAdminNavScroll;
      }

      const historyTarget = finalUrl.hash || !targetUrl.hash
        ? finalUrl.href
        : `${finalUrl.pathname}${finalUrl.search}${targetUrl.hash}`;

      if (!fromPopstate) {
        if (replace) history.replaceState({ spa: true }, "", historyTarget);
        else history.pushState({ spa: true }, "", historyTarget);
      }

      const animTarget = sameAdmin
        ? currentMain.querySelector(".admin-main")
        : (samePortal ? currentMain.querySelector(".portal-content") : currentMain);
      animatePane(animTarget);

      await collectAndRunScripts(virtualMainScriptsContainer, nextDoc);

      const effectiveHash = finalUrl.hash || targetUrl.hash;
      const restorePreservedScroll = () => {
        if (isAdminNow) {
          const nextAdminMain = currentMain.querySelector(".admin-main");
          if (nextAdminMain) {
            const maxAdmin = Math.max(0, nextAdminMain.scrollHeight - nextAdminMain.clientHeight);
            nextAdminMain.scrollTo({ top: Math.min(curAdminScroll, maxAdmin), left: 0, behavior: "instant" });
          }
        }
        const maxWin = Math.max(0, document.documentElement.scrollHeight - window.innerHeight);
        const targetY = Math.min(prevWindowScroll, maxWin);
        window.scrollTo({ top: targetY, left: 0, behavior: "instant" });
        const lenis = window.__LIBRARYHUB_LENIS__;
        if (lenis && !isAdminNow) {
          lenis.scrollTo(targetY, { immediate: true, force: true });
        }
      };

      if (!effectiveHash) {
        if (preserveScroll) {
          restorePreservedScroll();
        } else {
          if (isAdminNow) {
            currentMain.querySelector(".admin-main")?.scrollTo({ top: 0, left: 0, behavior: "instant" });
          }
          window.scrollTo({ top: 0, left: 0, behavior: "instant" });
        }
      }

      window.LibraryHub?.reinitCommon?.();
      window.LibraryHub?.reinitMotion?.();

      if (effectiveHash && scrollToHash(effectiveHash)) {
        // Scrolled to target hash
      } else if (preserveScroll) {
        restorePreservedScroll();
        requestAnimationFrame(() => restorePreservedScroll());
      }
    } catch (err) {
      if (err?.name !== "AbortError") {
        location.assign(targetUrl.href);
      }
    } finally {
      if (activeController === controller) activeController = null;
      window.LibraryHub?.progressDone?.();
    }
  };

  const reload = (options = {}) =>
    navigate(`${location.pathname}${location.search}${location.hash}`, {
      replace: true,
      preserveScroll: options.preserveScroll !== false,
      bypassCache: true
    });

  window.__LH_SPA_NAVIGATE__ = navigate;
  window.__LH_SPA_RELOAD__ = reload;

  // Intercept internal link clicks
  document.addEventListener("click", (event) => {
    if (event.defaultPrevented || event.button !== 0) return;
    if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    const link = event.target.closest("a[href]");
    if (!link) return;
    if (link.target && link.target !== "_self") return;
    if (link.hasAttribute("download") || link.hasAttribute("data-no-spa")) return;
    const rawHref = link.getAttribute("href") || "";
    if (!rawHref || rawHref.startsWith("javascript:") || rawHref.startsWith("mailto:") || rawHref.startsWith("tel:")) return;
    if (rawHref.startsWith("#")) return;

    let url;
    try { url = new URL(rawHref, location.href); } catch { return; }
    if (!isEligibleUrl(url)) return;

    event.preventDefault();
    navigate(url.href, { preserveScroll: !link.hasAttribute("data-scroll-top") });
  });

  // Intercept GET forms (filters, search bars, analytics range)
  document.addEventListener("submit", (event) => {
    if (event.defaultPrevented) return;
    const form = event.target;
    if (!(form instanceof HTMLFormElement)) return;
    if (form.hasAttribute("data-no-spa")) return;
    const method = (form.getAttribute("method") || "get").trim().toLowerCase();
    if (method !== "get") return;

    const actionRaw = form.getAttribute("action") || `${location.pathname}${location.search}`;
    let targetUrl;
    try { targetUrl = new URL(actionRaw, location.href); } catch { return; }
    if (!isEligibleUrl(targetUrl)) return;

    const params = new URLSearchParams();
    for (const [k, v] of new FormData(form)) {
      if (typeof v === "string") params.append(k, v);
    }
    targetUrl.search = params.toString();

    event.preventDefault();
    navigate(targetUrl.href, { preserveScroll: !form.hasAttribute("data-scroll-top") });
  });

  // Hover prefetch
  document.addEventListener("pointerenter", (event) => {
    const link = event.target instanceof Element ? event.target.closest("a[href]") : null;
    if (!link || link.hasAttribute("data-no-spa") || link.hasAttribute("download")) return;
    const rawHref = link.getAttribute("href") || "";
    if (!rawHref || rawHref.startsWith("#")) return;
    clearTimeout(hoverTimer);
    hoverTimer = setTimeout(() => prefetchUrl(rawHref), 65);
  }, true);

  document.addEventListener("pointerleave", (event) => {
    if (event.target instanceof Element && event.target.closest("a[href]")) {
      clearTimeout(hoverTimer);
    }
  }, true);

  // Browser Back / Forward navigation
  window.addEventListener("popstate", () => {
    navigate(location.href, { fromPopstate: true, bypassCache: false });
  });
})();
