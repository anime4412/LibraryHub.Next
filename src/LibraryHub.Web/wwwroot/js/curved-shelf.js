(() => {
  const root = document.getElementById('vhsArchiveHero');
  const initialBooks = Array.isArray(window.__LIBRARYHUB_SHELF_BOOKS__) ? window.__LIBRARYHUB_SHELF_BOOKS__ : [];
  if (!root || initialBooks.length === 0) return;

  const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const isFinePointer = window.matchMedia('(pointer: fine)').matches;

  const viewport = document.getElementById('vhsShelfViewport');
  const stage = document.getElementById('vhs3DStage');
  const probe = document.getElementById('vhsHeightProbe');
  const playRing = document.getElementById('vhsPlayRing');
  const titleWrap = document.getElementById('vhsTitleWrap');
  const subWrap = document.getElementById('vhsSubWrap');
  const yearWrap = document.getElementById('vhsYearWrap');
  const arrowPrev = document.getElementById('vhsArrowPrev');
  const arrowNext = document.getElementById('vhsArrowNext');
  const timelineEl = document.getElementById('vhsTimeline');
  const timelineDot = document.getElementById('vhsTimelineDot');
  const timelineTicks = document.getElementById('vhsTimelineTicks');
  const bookCounter = document.getElementById('vhsBookCounter');
  const heroBookCountEl = document.getElementById('vhsHeroBookCount');
  const footerShelfCountEl = document.getElementById('vhsFooterShelfCount');
  const newBookBanner = document.getElementById('vhsNewBookBanner');
  const newBookBannerText = document.getElementById('vhsNewBookBannerText');
  const cursor = document.getElementById('vhsCursor');

  // Detail Sheet elements
  const detailSheet = document.getElementById('vhsDetailSheet');
  const detailClose = document.getElementById('vhsDetailClose');
  const detailSub = document.getElementById('vhsDetailSub');
  const detailTitle = document.getElementById('vhsDetailTitle');
  const detailMeta = document.getElementById('vhsDetailMeta');
  const detailSynopsis = document.getElementById('vhsDetailSynopsis');
  const detailCredit = document.getElementById('vhsDetailCredit');
  const detailLink = document.getElementById('vhsDetailLink');
  const detailBorrowBtn = document.getElementById('vhsDetailBorrowBtn');
  const posterImg = document.getElementById('vhsPosterImg');
  const inkBlobs = [0, 1, 2, 3, 4, 5, 6].map((i) => ({
    el: document.getElementById(`vhsInkBlob${i}`),
    delay: [0, 120, 220, 300, 360, 420, 180][i]
  }));

  const KNOWN_IDS_KEY = 'lh_shelf_known_ids_v1';
  const FOCUS_NEW_ID_KEY = 'lh_focus_new_book_id';

  const SPINE_PALETTES = [
    ['#1B3F9E', '#ECE6DA', '#E04D36'],
    ['#183D35', '#F3EDE1', '#D4AF37'],
    ['#7C2D23', '#F5EFE4', '#E5B85C'],
    ['#1E2430', '#EDE7DB', '#5C85D6'],
    ['#3D2B1F', '#F4EDE0', '#D97B48'],
    ['#263A29', '#F0EAE0', '#C7A951'],
    ['#3A2442', '#F3EDF4', '#D79E5B'],
    ['#14293D', '#EBF1F6', '#D46046']
  ];

  function loadKnownIds() {
    try {
      const raw = localStorage.getItem(KNOWN_IDS_KEY);
      if (!raw) return null;
      const parsed = JSON.parse(raw);
      return Array.isArray(parsed) && parsed.length > 0 ? new Set(parsed.map(Number)) : null;
    } catch {
      return null;
    }
  }

  function saveKnownIds(list) {
    try {
      localStorage.setItem(KNOWN_IDS_KEY, JSON.stringify(list.map((b) => Number(b.id))));
    } catch {
      /* ignore */
    }
  }

  function consumeSessionFocusId() {
    try {
      const raw = sessionStorage.getItem(FOCUS_NEW_ID_KEY);
      if (!raw) return null;
      sessionStorage.removeItem(FOCUS_NEW_ID_KEY);
      const num = Number(raw);
      return Number.isFinite(num) && num > 0 ? num : null;
    } catch {
      return null;
    }
  }

  function makeFallbackCover(book, idx) {
    const pal = SPINE_PALETTES[idx % SPINE_PALETTES.length];
    const c = document.createElement('canvas');
    c.width = 474;
    c.height = 720;
    const ctx = c.getContext('2d');

    ctx.fillStyle = pal[0];
    ctx.fillRect(0, 0, c.width, c.height);

    // Subtle paper grain
    ctx.fillStyle = 'rgba(255,255,255,0.03)';
    for (let i = 0; i < 1600; i++) {
      const x = Math.abs((Math.sin(i * 12.9898) * 43758.5453) % 1) * c.width;
      const y = Math.abs((Math.sin(i * 78.233) * 43758.5453) % 1) * c.height;
      ctx.fillRect(x, y, 2, 2);
    }

    ctx.strokeStyle = pal[2];
    ctx.lineWidth = 3;
    ctx.strokeRect(24, 24, c.width - 48, c.height - 48);

    ctx.fillStyle = pal[1];
    ctx.textAlign = 'center';
    ctx.font = '600 13px "Be Vietnam Pro", "Inter Tight", sans-serif';
    ctx.fillText('LIBRARYHUB · ARCHIVE EDITION', c.width / 2, 70);

    if (book.isNew) {
      ctx.fillStyle = '#F59E0B';
      ctx.beginPath();
      if (typeof ctx.roundRect === 'function') {
        ctx.roundRect(c.width - 148, 38, 108, 28, 14);
      } else {
        ctx.rect(c.width - 148, 38, 108, 28);
      }
      ctx.fill();
      ctx.fillStyle = '#1A1209';
      ctx.font = '700 11px "Be Vietnam Pro", "Inter Tight", sans-serif';
      ctx.fillText('MỚI LÊN KỆ', c.width - 94, 56);
    }

    // Title wrapping with Vietnamese font stack
    const words = String(book.title || '').split(/\s+/);
    const lines = [];
    let cur = '';
    ctx.fillStyle = pal[1];
    ctx.font = '700 38px "Be Vietnam Pro", "Newsreader", serif';
    for (const w of words) {
      const t = cur ? `${cur} ${w}` : w;
      if (ctx.measureText(t).width > c.width - 96 && cur) {
        lines.push(cur);
        cur = w;
      } else {
        cur = t;
      }
    }
    if (cur) lines.push(cur);

    let y = 248;
    for (const l of lines.slice(0, 4)) {
      ctx.fillText(l, c.width / 2, y);
      y += 48;
    }

    ctx.fillStyle = pal[2];
    ctx.fillRect(c.width / 2 - 36, y + 18, 72, 2);

    ctx.fillStyle = pal[1];
    ctx.font = '500 20px "Be Vietnam Pro", "Inter Tight", sans-serif';
    ctx.fillText(String(book.author || '').slice(0, 32), c.width / 2, c.height - 96);

    ctx.font = '600 12px "Be Vietnam Pro", "Inter Tight", sans-serif';
    ctx.fillStyle = pal[2];
    ctx.fillText(`${book.year || 'ARCHIVE'} · ${book.category || ''}`.toUpperCase(), c.width / 2, c.height - 62);
    return c.toDataURL('image/png');
  }

  function makeSpineCanvas(book, idx, overrideBg = null) {
    const pal = SPINE_PALETTES[idx % SPINE_PALETTES.length];
    const bg = overrideBg || pal[0];
    const c = document.createElement('canvas');
    c.width = 160;
    c.height = 960;
    const ctx = c.getContext('2d');

    ctx.fillStyle = bg;
    ctx.fillRect(0, 0, c.width, c.height);

    // Edge wear & cardboard crease shading
    const grad = ctx.createLinearGradient(0, 0, c.width, 0);
    grad.addColorStop(0, 'rgba(0,0,0,0.42)');
    grad.addColorStop(0.18, 'rgba(255,255,255,0.08)');
    grad.addColorStop(0.82, 'rgba(0,0,0,0.05)');
    grad.addColorStop(1, 'rgba(0,0,0,0.45)');
    ctx.fillStyle = grad;
    ctx.fillRect(0, 0, c.width, c.height);

    // Compute brightness to ensure high-contrast ink/cream spine text
    let isLightBg = false;
    if (overrideBg) {
      const m = overrideBg.match(/\d+/g);
      if (m && m.length >= 3) {
        const lum = 0.299 * +m[0] + 0.587 * +m[1] + 0.114 * +m[2];
        isLightBg = lum > 145;
      }
    }

    const ink = isLightBg ? '#181818' : pal[1];
    const accent = book.isNew ? '#F59E0B' : (isLightBg ? '#1F3FB0' : pal[2]);

    // Top miniature geometric illustration badge
    ctx.strokeStyle = accent;
    ctx.lineWidth = 3;
    ctx.strokeRect(32, 38, c.width - 64, 96);
    ctx.fillStyle = accent;
    ctx.beginPath();
    ctx.arc(c.width / 2, 80, 20, 0, Math.PI * 2);
    ctx.fill();

    if (book.isNew) {
      ctx.fillStyle = '#F59E0B';
      ctx.textAlign = 'center';
      ctx.font = '700 18px "Be Vietnam Pro", "Inter Tight", sans-serif';
      ctx.fillText('MỚI', c.width / 2, 124);
    }

    // Vertical condensed serif title
    ctx.save();
    ctx.translate(c.width / 2, c.height / 2 - 20);
    ctx.rotate(-Math.PI / 2);
    ctx.fillStyle = ink;
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.font = '700 40px "Be Vietnam Pro", "Newsreader", Georgia, serif';
    ctx.fillText(String(book.title || '').slice(0, 22), 0, 0);
    ctx.restore();

    // Author surname + Year box at bottom
    const surname = String(book.author || 'ARCHIVE').trim().split(/\s+/).pop().toUpperCase().slice(0, 10);
    ctx.fillStyle = accent;
    ctx.textAlign = 'center';
    ctx.font = '600 18px "Be Vietnam Pro", "Inter Tight", sans-serif';
    ctx.fillText(surname, c.width / 2, c.height - 135);

    ctx.strokeStyle = ink;
    ctx.lineWidth = 2.5;
    ctx.strokeRect(30, c.height - 102, c.width - 60, 48);
    ctx.fillStyle = ink;
    ctx.font = '700 20px "Be Vietnam Pro", "Inter Tight", sans-serif';
    ctx.fillText(book.year > 0 ? String(book.year) : 'BOOK', c.width / 2, c.height - 71);

    return c.toDataURL('image/png');
  }

  function sampleCoverBg(img) {
    try {
      const s = document.createElement('canvas');
      s.width = 16;
      s.height = 16;
      const sx = s.getContext('2d');
      sx.drawImage(img, 0, 0, 16, 16);
      const d = sx.getImageData(0, 0, 16, 16).data;
      let r = 0, g = 0, b = 0, n = 0;
      for (let i = 0; i < d.length; i += 4) {
        if (d[i + 3] < 128) continue;
        r += d[i]; g += d[i + 1]; b += d[i + 2]; n++;
      }
      if (!n) return null;
      return `rgb(${Math.round(r / n)}, ${Math.round(g / n)}, ${Math.round(b / n)})`;
    } catch {
      return null;
    }
  }

  // Mutable 3D Shelf State (updated seamlessly whenever new books arrive)
  let books = [];
  let N = 0;
  let COPIES = 3;
  let TOTAL = 0;
  let minYear = 1955;
  let maxYear = 2026;
  let yearSpan = 71;
  let tapes = [];
  let fallbackCovers = [];
  let spineUrls = [];
  let currentBuildGeneration = 0;

  let s = 0;
  let T = 0;
  let activeBookIdx = 0;
  let timelineYear = 2026;
  let isDetailOpen = false;
  let isDragging = false;
  let hasMovedDrag = false;
  let dragStartX = 0;
  let dragStartT = 0;
  let mouseX = window.innerWidth / 2;
  let mouseY = window.innerHeight / 2;
  let cursorX = mouseX;
  let cursorY = mouseY;
  let tiltX = 0;
  let tiltY = 0;
  let hoveredTape = null;
  let hoveredTarget = null;
  let ptrX = 0.5;
  let ptrY = 0.45;
  let isDarkTheme = document.documentElement.dataset.theme === 'dark';
  let detailAnimations = [];
  let disposed = false;
  let latestNewBookId = null;

  function normalizeBookList(rawList, newlyAddedIds) {
    return rawList.map((raw) => {
      const id = Number(raw.id);
      const isNew = Boolean(raw.isNew) || (newlyAddedIds ? newlyAddedIds.has(id) : false);
      return {
        ...raw,
        id,
        year: Number(raw.year) || 0,
        pages: Number(raw.pages) || 200,
        available: Number(raw.available) || 0,
        createdAt: Number(raw.createdAt) || 0,
        isNew
      };
    });
  }

  function findNewestBook(list) {
    const newOnes = list.filter((b) => b.isNew);
    if (!newOnes.length) return null;
    return [...newOnes].sort((a, b) => (b.createdAt - a.createdAt) || (b.id - a.id))[0];
  }

  function updateNewBookBanner() {
    if (!newBookBanner || !newBookBannerText) return;
    const newOnes = books.filter((b) => b.isNew);
    if (newOnes.length === 0) {
      latestNewBookId = null;
      newBookBanner.hidden = true;
      return;
    }
    const newest = [...newOnes].sort((a, b) => (b.createdAt - a.createdAt) || (b.id - a.id))[0];
    latestNewBookId = newest.id;
    const suffix = newOnes.length > 1 ? ` (+${newOnes.length - 1})` : '';
    newBookBannerText.textContent = `Sách 3D mới: ${newest.title}${suffix}`;
    newBookBanner.title = `Nhảy tới sách 3D mới: ${newest.title}`;
    newBookBanner.hidden = false;
  }

  function buildTimelineTicks() {
    const validYears = books.map((b) => b.year).filter((y) => y > 0);
    const minYearRaw = validYears.length ? Math.min(...validYears) : 1955;
    const maxYearRaw = validYears.length ? Math.max(...validYears) : 2026;
    minYear = Math.floor(minYearRaw / 5) * 5;
    maxYear = Math.max(minYear + 10, Math.ceil(maxYearRaw / 5) * 5);
    yearSpan = Math.max(1, maxYear - minYear);
    const labelStep = yearSpan <= 40 ? 5 : yearSpan <= 85 ? 10 : yearSpan <= 165 ? 20 : 25;
    const minorStep = labelStep >= 20 ? 5 : 1;

    if (!timelineTicks) return;
    timelineTicks.replaceChildren();
    for (let y = minYear; y <= maxYear; y += minorStep) {
      const pct = ((y - minYear) / yearSpan) * 100;
      const isMultiple = y % labelStep === 0;
      const isEdge = y === minYear || y === maxYear;
      const tooCloseToMin = y !== minYear && ((y - minYear) / yearSpan) * 100 < 6.5;
      const tooCloseToMax = y !== maxYear && ((maxYear - y) / yearSpan) * 100 < 6.5;
      const shouldLabel = isEdge || (isMultiple && !tooCloseToMin && !tooCloseToMax);
      const isMajor = isMultiple || isEdge;
      const tick = document.createElement('div');
      tick.className = `vhs-tick ${isMajor ? 'vhs-tick-major' : 'vhs-tick-minor'}`;
      tick.style.left = `${pct}%`;
      timelineTicks.appendChild(tick);

      if (shouldLabel) {
        const lbl = document.createElement('div');
        lbl.className = 'vhs-tick-label';
        if (y === minYear) lbl.classList.add('align-left');
        if (y === maxYear) lbl.classList.add('align-right');
        lbl.style.left = `${pct}%`;
        lbl.textContent = String(y);
        timelineTicks.appendChild(lbl);
      }
    }
  }

  function rel(v, curS) {
    if (TOTAL <= 0) return 0;
    let r = (v - curS) % TOTAL;
    if (r < -TOTAL / 2) r += TOTAL;
    if (r >= TOTAL / 2) r -= TOTAL;
    return r;
  }

  function jumpToBookId(bookId, animate = true) {
    const idx = books.findIndex((b) => b.id === Number(bookId));
    if (idx < 0) return false;
    const curIdx = ((Math.round(T) % N) + N) % N;
    let stepDiff = idx - curIdx;
    if (stepDiff > N / 2) stepDiff -= N;
    if (stepDiff < -N / 2) stepDiff += N;
    T = Math.round(T + stepDiff);
    if (!animate || reducedMotion) {
      s = T;
    }
    return true;
  }

  // Mask Slide Caption Swap (no opacity fades, mask clip slide per prompt)
  function swapMaskedText(wrapEl, text, className, dir) {
    if (!wrapEl) return;
    const oldItems = [...wrapEl.querySelectorAll('.vhs-mask-item')];
    if (oldItems.length === 1 && oldItems[0].textContent === text) return;

    const nextEl = document.createElement('span');
    nextEl.className = `vhs-mask-item ${className}`;
    nextEl.textContent = text;
    wrapEl.appendChild(nextEl);

    if (reducedMotion || dir === 0) {
      oldItems.forEach((o) => o.remove());
      return;
    }

    const duration = 650;
    const easing = 'cubic-bezier(0.2, 0.8, 0.2, 1)';
    nextEl.animate(
      [
        { transform: `translateY(${dir * 105}%)` },
        { transform: 'translateY(0)' }
      ],
      { duration, easing, fill: 'both' }
    );

    oldItems.forEach((old) => {
      const currentTransform = getComputedStyle(old).transform;
      const startTransform = currentTransform && currentTransform !== 'none' ? currentTransform : 'translateY(0)';
      const anim = old.animate(
        [
          { transform: startTransform },
          { transform: `translateY(${-dir * 105}%)` }
        ],
        { duration, easing, fill: 'both' }
      );
      anim.onfinish = () => old.remove();
    });
  }

  function updateCaption(bookIdx, dir) {
    const b = books[bookIdx];
    if (!b) return;
    const titleLabel = b.title;
    const newPrefix = b.isNew ? 'MỚI · ' : '';
    swapMaskedText(titleWrap, titleLabel, 'vhs-title', dir);
    swapMaskedText(subWrap, `${newPrefix}${b.author || 'THƯ VIỆN'} / ${b.category || 'SÁCH'}`, 'vhs-subtitle vhs-lbl', dir);
    const yearPart = b.year > 0 ? String(b.year) : 'SÁCH THƯ VIỆN';
    const availPart = b.available > 0 ? `CÒN ${b.available} CUỐN` : 'HẾT SÁCH';
    swapMaskedText(yearWrap, `${yearPart} — ${b.category || 'VĂN HỌC'} · ${availPart}`, 'vhs-year-genre', dir);

    if (bookCounter) bookCounter.textContent = `${bookIdx + 1} / ${N}`;
  }

  function pickTargetBookIndex(options = {}) {
    if (options.focusBookId) {
      const idx = books.findIndex((b) => b.id === Number(options.focusBookId));
      if (idx >= 0) return idx;
    }
    const newest = findNewestBook(books);
    if (newest) {
      const idx = books.findIndex((b) => b.id === newest.id);
      if (idx >= 0) return idx;
    }
    if (options.preserveBookId) {
      const idx = books.findIndex((b) => b.id === Number(options.preserveBookId));
      if (idx >= 0) return idx;
    }
    return N > 8 ? Math.min(5, Math.floor(N / 3)) : 0;
  }

  function rebuildShelf(nextRawList, options = {}) {
    if (!Array.isArray(nextRawList) || nextRawList.length === 0) return;
    const newlyAddedIds = options.newlyAddedIds instanceof Set ? options.newlyAddedIds : new Set();

    books = normalizeBookList(nextRawList, newlyAddedIds);
    N = books.length;
    COPIES = Math.max(3, Math.ceil(36 / N));
    TOTAL = COPIES * N;
    currentBuildGeneration += 1;
    const buildGen = currentBuildGeneration;

    buildTimelineTicks();

    if (heroBookCountEl) heroBookCountEl.textContent = String(N);
    if (footerShelfCountEl) footerShelfCountEl.textContent = `LIBRARYHUB · KỆ SÁCH 3D (${N} CUỐN)`;

    hoveredTape = null;
    tapes = [];
    fallbackCovers = books.map((b, idx) => makeFallbackCover(b, idx));
    spineUrls = books.map((b, idx) => makeSpineCanvas(b, idx));

    books.forEach((b, idx) => {
      if (!b.cover) return;
      const img = new Image();
      img.crossOrigin = 'anonymous';
      img.onload = () => {
        if (disposed || buildGen !== currentBuildGeneration) return;
        const sampled = sampleCoverBg(img);
        if (!sampled) return;
        const tintedSpine = makeSpineCanvas(b, idx, sampled);
        spineUrls[idx] = tintedSpine;
        tapes.forEach((t) => {
          if (t.bookIdx === idx) t.spEl.style.backgroundImage = `url("${tintedSpine}")`;
        });
      };
      img.src = b.cover;
    });

    stage.replaceChildren();
    const frag = document.createDocumentFragment();
    for (let copy = 0; copy < COPIES; copy++) {
      for (let i = 0; i < N; i++) {
        const v = copy * N + i;
        const b = books[i];

        const tapeEl = document.createElement('div');
        tapeEl.className = 'vhs-tape';
        if (b.isNew) tapeEl.classList.add('is-new-book');
        if (newlyAddedIds.has(b.id) || (options.highlightBookId && Number(options.highlightBookId) === b.id)) {
          tapeEl.classList.add('is-new-arrival');
        }

        const spEl = document.createElement('div');
        spEl.className = 'vhs-face vhs-sp';
        spEl.style.backgroundImage = `url("${spineUrls[i]}")`;

        const cvEl = document.createElement('div');
        cvEl.className = 'vhs-face vhs-cv';
        cvEl.style.backgroundImage = b.cover
          ? `url("${b.cover}"), url("${fallbackCovers[i]}")`
          : `url("${fallbackCovers[i]}")`;

        if (b.isNew) {
          const badge = document.createElement('span');
          badge.className = 'vhs-cover-new-badge';
          badge.setAttribute('aria-hidden', 'true');
          badge.textContent = 'MỚI';
          cvEl.appendChild(badge);
        }

        tapeEl.append(spEl, cvEl);
        frag.appendChild(tapeEl);

        const tapeObj = { v, bookIdx: i, el: tapeEl, spEl, cvEl, lift: 0, visible: true };
        tapeEl.addEventListener('pointerenter', () => { hoveredTape = tapeObj; });
        tapeEl.addEventListener('pointerleave', () => { if (hoveredTape === tapeObj) hoveredTape = null; });
        tapeEl.addEventListener('click', () => {
          if (hasMovedDrag || isDetailOpen) return;
          const r = rel(tapeObj.v, s);
          if (Math.abs(r) < 0.5) openDetail();
          else T = Math.round(T + r);
        });
        tapes.push(tapeObj);
      }
    }
    stage.appendChild(frag);

    const targetBookIdx = pickTargetBookIndex(options);
    const centerBase = Math.floor(COPIES / 2) * N + targetBookIdx;

    if (options.animateGlide && !reducedMotion && options.focusBookId) {
      // Place s slightly offset so the newly added 3D book visibly glides to center focus
      T = centerBase;
      s = centerBase - 2;
      activeBookIdx = ((Math.round(s) % N) + N) % N;
      updateCaption(targetBookIdx, 1);
    } else {
      s = centerBase;
      T = centerBase;
      activeBookIdx = targetBookIdx;
      timelineYear = books[activeBookIdx].year > 0 ? books[activeBookIdx].year : maxYear;
      updateCaption(activeBookIdx, 0);
    }

    updateNewBookBanner();
    saveKnownIds(books);
  }

  // Arc Geometry State (cached on resize/scroll — zero layout thrash inside rAF)
  let H = 320, ws = 54, d = 168, gap = 11, U = 416;
  let cyPct = 48;
  let heroLeft = 0, heroTop = 0, heroWidth = window.innerWidth, heroHeight = 680;
  const P = 1400;
  let XS = [];

  function recomputeXS() {
    XS = [0];
    let acc = 0;
    const steps = Math.ceil((3 * U) / 2);
    for (let i = 1; i <= steps; i++) {
      const u = i * 2;
      acc += 2 / (1 + Math.pow(u / U, 1.6));
      XS[i] = acc;
    }
  }

  function syncHeroRect() {
    const r = root.getBoundingClientRect();
    heroLeft = r.left;
    heroTop = r.top;
    heroWidth = r.width || window.innerWidth;
    heroHeight = r.height || 680;
  }

  function syncMeasurements() {
    H = probe.clientHeight || 320;
    ws = (H * 116) / 720;
    d = (H * 474) / 720;
    gap = H * 0.032;
    U = window.innerWidth <= 767 ? H * 1.15 : H * 1.45;
    cyPct = parseFloat(getComputedStyle(root).getPropertyValue('--cy')) || 48;
    recomputeXS();
    root.style.setProperty('--ws', `${ws}px`);
    root.style.setProperty('--d', `${d}px`);
    syncHeroRect();
  }
  syncMeasurements();
  let cleanupResizeWebgl = null;
  window.addEventListener('resize', syncMeasurements, { passive: true });
  window.addEventListener('scroll', syncHeroRect, { passive: true });

  const smoothstep = (val) => {
    const x = Math.max(0, Math.min(1, val));
    return x * x * (3 - 2 * x);
  };

  const B = (r) => (Math.abs(r) < 1 ? (r + Math.sin(Math.PI * r) / Math.PI) / 2 : r > 0 ? 0.5 : -0.5);
  const F = (r) => r * (ws + gap) + (d - ws + 1.4 * gap) * B(r);
  const scl = (u) => 1 / (1 + Math.pow(Math.abs(u) / U, 1.6));
  function xsc(u) {
    const idx = Math.min(XS.length - 1, Math.round(Math.abs(u) / 2));
    return (u >= 0 ? 1 : -1) * (XS[idx] || 0);
  }

  // Initial discovery check against previously known IDs in localStorage + explicit admin focus ID
  const previouslyKnownIds = loadKnownIds();
  const discoveredIds = new Set();
  if (previouslyKnownIds) {
    for (const b of initialBooks) {
      if (!previouslyKnownIds.has(Number(b.id))) discoveredIds.add(Number(b.id));
    }
  }
  const sessionFocusId = consumeSessionFocusId();
  const initialFocusId = sessionFocusId || (discoveredIds.size > 0 ? [...discoveredIds].sort((a, b) => b - a)[0] : null);
  rebuildShelf(initialBooks, {
    focusBookId: initialFocusId,
    highlightBookId: initialFocusId,
    newlyAddedIds: discoveredIds,
    animateGlide: Boolean(initialFocusId)
  });

  // Inputs
  root.addEventListener('pointerenter', () => {
    if (isFinePointer) {
      root.classList.add('is-cursor-active');
      cursor?.classList.add('visible');
    }
  });
  root.addEventListener('pointerleave', () => {
    hoveredTarget = null;
    root.classList.remove('is-cursor-active');
    cursor?.classList.remove('visible');
  });

  root.addEventListener('pointermove', (e) => {
    hoveredTarget = e.target;
    if (heroWidth > 0 && heroHeight > 0) {
      ptrX = (e.clientX - heroLeft) / heroWidth;
      ptrY = (e.clientY - heroTop) / heroHeight;
    }
  }, { passive: true });

  const onWindowPointerMove = (e) => {
    mouseX = e.clientX;
    mouseY = e.clientY;
    if (!isDragging || isDetailOpen) return;
    const dx = e.clientX - dragStartX;
    if (Math.abs(dx) > 5) hasMovedDrag = true;
    T = dragStartT - dx / (ws + gap);
  };
  window.addEventListener('pointermove', onWindowPointerMove);

  root.addEventListener('pointerdown', (e) => {
    if (isDetailOpen) return;
    if (e.target.closest('.vhs-arrow, .vhs-timeline, .vhs-play-ring, .rh-hero-topbar, .vhs-detail')) return;
    isDragging = true;
    hasMovedDrag = false;
    dragStartX = e.clientX;
    dragStartT = T;
  });

  const onWindowPointerUp = () => {
    if (!isDragging) return;
    isDragging = false;
    T = Math.round(T);
  };
  window.addEventListener('pointerup', onWindowPointerUp);

  // Wheel horizontal / Shift+wheel only so vertical scroll to Catalog works seamlessly
  let wheelTimer = null;
  root.addEventListener('wheel', (e) => {
    if (isDetailOpen) return;
    if (!e.shiftKey && Math.abs(e.deltaX) <= Math.abs(e.deltaY)) return;
    e.preventDefault();
    const delta = Math.abs(e.deltaX) > Math.abs(e.deltaY) ? e.deltaX : e.deltaY;
    T += (delta / (ws + gap)) * 0.5;
    clearTimeout(wheelTimer);
    wheelTimer = setTimeout(() => { T = Math.round(T); }, 160);
  }, { passive: false });

  const onWindowKeyDown = (e) => {
    if (disposed || !root.isConnected) return;
    if (e.target.closest('input, textarea, select')) return;
    if (isDetailOpen) {
      if (e.key === 'Escape') closeDetail();
      return;
    }
    if (e.key === 'ArrowLeft') T = Math.round(T - 1);
    else if (e.key === 'ArrowRight') T = Math.round(T + 1);
    else if (e.key === 'Enter' && root.matches(':hover')) openDetail();
  };
  window.addEventListener('keydown', onWindowKeyDown);

  arrowPrev?.addEventListener('click', () => { T = Math.round(T - 1); });
  arrowNext?.addEventListener('click', () => { T = Math.round(T + 1); });
  playRing?.addEventListener('click', openDetail);
  newBookBanner?.addEventListener('click', () => {
    if (latestNewBookId) jumpToBookId(latestNewBookId, true);
  });

  timelineEl?.addEventListener('click', (e) => {
    const rect = timelineEl.getBoundingClientRect();
    const pct = Math.max(0, Math.min(1, (e.clientX - rect.left) / rect.width));
    const clickedYear = minYear + pct * yearSpan;

    // Nearest book to clicked year
    let bestIdx = 0;
    let bestDiff = Infinity;
    books.forEach((b, idx) => {
      const by = b.year > 0 ? b.year : maxYear;
      const diff = Math.abs(by - clickedYear);
      if (diff < bestDiff) {
        bestDiff = diff;
        bestIdx = idx;
      }
    });

    const curIdx = ((Math.round(T) % N) + N) % N;
    let stepDiff = bestIdx - curIdx;
    if (stepDiff > N / 2) stepDiff -= N;
    if (stepDiff < -N / 2) stepDiff += N;
    T = Math.round(T + stepDiff);
  });

  // Active front cover DOM element lookup
  function getActiveCoverEl() {
    let best = null;
    let bestAbs = Infinity;
    for (const t of tapes) {
      const ar = Math.abs(rel(t.v, s));
      if (ar < bestAbs) {
        bestAbs = ar;
        best = t.cvEl;
      }
    }
    return best;
  }

  // Detail Sheet (Ink Bleed Poster + Clip-Path Grow)
  function openDetail() {
    if (isDetailOpen) return;
    T = Math.round(T);
    s = T;
    const idx = ((Math.round(s) % N) + N) % N;
    const book = books[idx];
    if (!book || !detailSheet) return;

    isDetailOpen = true;
    root.classList.remove('is-cursor-active');
    cursor?.classList.remove('visible');

    detailSub.textContent = `${book.isNew ? 'SÁCH MỚI · ' : ''}${book.author || 'THƯ VIỆN'} · ${book.category || 'SÁCH'}`;
    detailTitle.textContent = book.title;
    detailMeta.textContent = `${book.year > 0 ? book.year : 'SÁCH THƯ VIỆN'} / ${book.category || 'CHUNG'} / ${book.pages || 200} TRANG · ISBN ${book.isbn || ''}`;
    detailSynopsis.textContent = book.description || 'Tác phẩm tuyển chọn thuộc bộ sưu tập LibraryHub.';
    detailCredit.textContent = `Tác giả: ${book.author || 'LibraryHub Archive'} · ${book.available > 0 ? `Còn ${book.available} cuốn sẵn sàng` : 'Hiện hết sách, có thể đặt trước'}`;
    detailLink.href = `/books/${book.id}`;

    if (detailBorrowBtn) {
      detailBorrowBtn.dataset.bookId = String(book.id);
      detailBorrowBtn.disabled = book.available <= 0;
      detailBorrowBtn.textContent = book.available > 0 ? '+ THÊM VÀO GIỎ MƯỢN' : 'HẾT SÁCH';
    }

    if (posterImg) {
      const fb = fallbackCovers[idx];
      posterImg.onerror = () => {
        if (posterImg.getAttribute('href') !== fb) posterImg.setAttribute('href', fb);
      };
      posterImg.setAttribute('href', book.cover || fb);
    }
    inkBlobs.forEach((b) => b.el?.setAttribute('r', '0'));

    detailAnimations.forEach((a) => a.cancel());
    detailAnimations = [];

    const coverEl = getActiveCoverEl();
    const rect = coverEl ? coverEl.getBoundingClientRect() : { top: 180, left: window.innerWidth / 2 - 110, right: window.innerWidth / 2 + 110, bottom: 520 };
    const top = Math.max(0, rect.top);
    const right = Math.max(0, window.innerWidth - rect.right);
    const bottom = Math.max(0, window.innerHeight - rect.bottom);
    const left = Math.max(0, rect.left);

    detailSheet.classList.add('is-open');
    detailSheet.setAttribute('aria-hidden', 'false');

    const durSheet = reducedMotion ? 1 : 1050;
    detailAnimations.push(
      detailSheet.animate(
        [
          { clipPath: `inset(${top}px ${right}px ${bottom}px ${left}px round 3px)` },
          { clipPath: 'inset(0px 0px 0px 0px round 0px)' }
        ],
        { duration: durSheet, easing: 'cubic-bezier(0.76, 0, 0.18, 1)', fill: 'both' }
      )
    );

    const textEls = detailSheet.querySelectorAll('.vhs-detail-anim');
    textEls.forEach((el, i) => {
      detailAnimations.push(
        el.animate(
          [{ transform: 'translateY(110%)' }, { transform: 'translateY(0)' }],
          {
            duration: reducedMotion ? 1 : 900,
            delay: reducedMotion ? 0 : 620 + i * 75,
            easing: 'cubic-bezier(0.2, 0.8, 0.2, 1)',
            fill: 'both'
          }
        )
      );
    });

    if (reducedMotion) {
      inkBlobs.forEach((b) => b.el?.setAttribute('r', '720'));
    } else {
      inkBlobs.forEach((b) => {
        if (!b.el) return;
        const startAt = performance.now() + 520 + b.delay;
        const stepInk = (now) => {
          if (!isDetailOpen) return;
          const p = Math.min(1, Math.max(0, (now - startAt) / 1250));
          const eased = 1 - Math.pow(1 - p, 3);
          b.el.setAttribute('r', String(eased * 720));
          if (p < 1) requestAnimationFrame(stepInk);
        };
        requestAnimationFrame(stepInk);
      });
    }
  }

  function closeDetail() {
    if (!isDetailOpen || !detailSheet) return;
    const coverEl = getActiveCoverEl();
    const rect = coverEl ? coverEl.getBoundingClientRect() : { top: 180, left: window.innerWidth / 2 - 110, right: window.innerWidth / 2 + 110, bottom: 520 };
    const top = Math.max(0, rect.top);
    const right = Math.max(0, window.innerWidth - rect.right);
    const bottom = Math.max(0, window.innerHeight - rect.bottom);
    const left = Math.max(0, rect.left);

    const anim = detailSheet.animate(
      [
        { clipPath: 'inset(0px 0px 0px 0px round 0px)' },
        { clipPath: `inset(${top}px ${right}px ${bottom}px ${left}px round 3px)` }
      ],
      { duration: reducedMotion ? 1 : 850, easing: 'cubic-bezier(0.76, 0, 0.18, 1)', fill: 'both' }
    );
    anim.onfinish = () => {
      isDetailOpen = false;
      detailSheet.classList.remove('is-open');
      detailSheet.setAttribute('aria-hidden', 'true');
      detailAnimations.forEach((a) => a.cancel());
      detailAnimations = [];
      anim.cancel();
    };
  }

  detailClose?.addEventListener('click', closeDetail);

  detailBorrowBtn?.addEventListener('click', async () => {
    const bookId = Number(detailBorrowBtn.dataset.bookId);
    if (!bookId || !window.LibraryHub || !window.LibraryHubBorrowCart) return;
    const tokenInput = document.querySelector('#catalog-antiforgery input[name="__RequestVerificationToken"]');
    if (!window.LibraryHub.setBusy(detailBorrowBtn, true, 'ĐANG THÊM…')) return;
    try {
      const formData = new FormData();
      formData.append('BookId', String(bookId));
      formData.append('ReturnUrl', `${location.pathname}${location.search}${location.hash}`);
      if (tokenInput?.value) formData.append('__RequestVerificationToken', tokenInput.value);
      const item = await window.LibraryHub.request('/borrow-cart/add', { method: 'POST', body: formData });
      const res = window.LibraryHubBorrowCart.add(item);
      window.LibraryHub.notify(res.message, res.error);
    } catch (error) {
      if (!error.authenticationRedirected) {
        window.LibraryHub.notify(error.message || 'Không thể thêm sách vào giỏ mượn.', true);
      }
    } finally {
      window.LibraryHub.setBusy(detailBorrowBtn, false);
    }
  });

  // Live Zero-Refresh Sync: automatically spawn a new 3D book whenever the database adds a book
  let isSyncing = false;
  async function syncFromServer(forceFocus = false) {
    if (disposed || !root.isConnected || isSyncing) return;
    isSyncing = true;
    try {
      const res = await fetch('/api/v1/books/shelf', { cache: 'no-store', credentials: 'same-origin' });
      if (!res.ok) return;
      const data = await res.json();
      const incoming = Array.isArray(data?.books) ? data.books : [];
      if (incoming.length === 0 || disposed || !root.isConnected) return;

      const currentById = new Map(books.map((b) => [b.id, b]));
      const added = incoming.filter((b) => !currentById.has(Number(b.id)));
      const changed = added.length > 0
        || incoming.length !== books.length
        || incoming.some((b) => {
          const prev = currentById.get(Number(b.id));
          return !prev
            || prev.title !== b.title
            || prev.cover !== b.cover
            || prev.available !== Number(b.available)
            || prev.year !== Number(b.year)
            || Boolean(prev.isNew) !== Boolean(b.isNew);
        });

      if (!changed) return;

      window.__LIBRARYHUB_SHELF_BOOKS__ = incoming;
      if (added.length > 0) {
        const newestAdded = [...added].sort((a, b) => (Number(b.createdAt) - Number(a.createdAt)) || (Number(b.id) - Number(a.id)))[0];
        const addedSet = new Set(added.map((x) => Number(x.id)));
        rebuildShelf(incoming, {
          focusBookId: newestAdded.id,
          highlightBookId: newestAdded.id,
          newlyAddedIds: addedSet,
          animateGlide: true
        });
        ensureHeroLoop();
        window.LibraryHub?.notify?.(`Kệ sách 3D vừa cập nhật thêm: “${newestAdded.title}”`, false);
      } else {
        const currentBookId = books[activeBookIdx]?.id;
        rebuildShelf(incoming, {
          focusBookId: forceFocus ? data?.newestNewBookId : null,
          preserveBookId: currentBookId,
          animateGlide: forceFocus && Boolean(data?.newestNewBookId)
        });
        ensureHeroLoop();
      }
    } catch {
      /* ignore transient network errors during background sync */
    } finally {
      isSyncing = false;
    }
  }

  let catalogChannel = null;
  if (typeof BroadcastChannel !== 'undefined') {
    try {
      catalogChannel = new BroadcastChannel('libraryhub-catalog');
      catalogChannel.onmessage = () => {
        if (!disposed && root.isConnected) syncFromServer(true);
      };
    } catch {
      catalogChannel = null;
    }
  }

  const onWindowFocus = () => {
    if (!disposed && root.isConnected && !isDetailOpen) syncFromServer(false);
  };
  window.addEventListener('focus', onWindowFocus);
  const syncTimer = window.setInterval(() => {
    if (!disposed && root.isConnected && !document.hidden && !isDetailOpen) syncFromServer(false);
  }, 12000);

  // Also check shortly after mount so cached SPA return or quick admin tab edits reflect immediately
  const initialSyncTimer = window.setTimeout(() => {
    if (!disposed && root.isConnected && !isDetailOpen) syncFromServer(false);
  }, 600);

  // Track global Light / Dark mode changes for ambient particle field
  function syncThemeState() {
    isDarkTheme = document.documentElement.dataset.theme === 'dark';
  }
  const themeObserver = new MutationObserver(syncThemeState);
  themeObserver.observe(document.documentElement, {
    attributes: true,
    attributeFilter: ['data-theme']
  });
  syncThemeState();

  // =========================================================================
  // 8. Hero Interactive Particle Field (merged into single hero rAF)
  // =========================================================================
  const webglCanvas = document.getElementById('rhWebglCanvas');

  let renderMotesFrame = null;
  if (webglCanvas) {
    const wCtx = webglCanvas.getContext('2d');
    let cw = 0;
    let ch = 0;
    const resizeWebgl = () => {
      syncHeroRect();
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      cw = Math.max(1, heroWidth);
      ch = Math.max(1, heroHeight);
      webglCanvas.width = Math.round(cw * dpr);
      webglCanvas.height = Math.round(ch * dpr);
      wCtx?.setTransform(dpr, 0, 0, dpr, 0, 0);
    };
    resizeWebgl();
    cleanupResizeWebgl = resizeWebgl;
    window.addEventListener('resize', resizeWebgl, { passive: true });

    const moteCount = window.innerWidth <= 767 ? 42 : 95;
    const motes = Array.from({ length: moteCount }, (_, i) => ({
      x: ((i * 73) % 100) / 100,
      y: ((i * 41) % 100) / 100,
      r: 1.1 + (i % 4) * 0.75,
      vx: ((i % 7) - 3) * 0.00018,
      vy: -0.00015 - (i % 5) * 0.00009,
      phase: i * 0.65
    }));

    renderMotesFrame = (now) => {
      if (!wCtx) return;

      wCtx.clearRect(0, 0, cw, ch);
      const scrollVel = Math.min(1.5, Math.abs(T - s) * 1.4);

      const gx = cw * (0.5 + (ptrX - 0.5) * 0.28);
      const gy = ch * (0.46 + (ptrY - 0.46) * 0.22);
      const grad = wCtx.createRadialGradient(gx, gy, 12, gx, gy, Math.max(cw, ch) * 0.42);
      if (isDarkTheme) {
        grad.addColorStop(0, 'rgba(56, 189, 248, 0.14)');
        grad.addColorStop(0.45, 'rgba(245, 158, 11, 0.08)');
        grad.addColorStop(1, 'rgba(15, 23, 42, 0)');
      } else {
        grad.addColorStop(0, 'rgba(255, 248, 220, 0.34)');
        grad.addColorStop(0.5, 'rgba(217, 119, 6, 0.09)');
        grad.addColorStop(1, 'rgba(255, 248, 220, 0)');
      }
      wCtx.fillStyle = grad;
      wCtx.fillRect(0, 0, cw, ch);

      for (const m of motes) {
        if (!reducedMotion) {
          const dx = ptrX - m.x;
          const dy = ptrY - m.y;
          const distSq = dx * dx + dy * dy + 0.02;
          m.x += m.vx + (dx / distSq) * 0.000018 + (T - s) * 0.0006;
          m.y += m.vy - scrollVel * 0.0004;
          if (m.x < 0) m.x += 1;
          if (m.x > 1) m.x -= 1;
          if (m.y < 0) m.y += 1;
          if (m.y > 1) m.y -= 1;
        }
        const alpha = 0.28 + 0.45 * Math.sin(now * 0.0022 + m.phase);
        wCtx.beginPath();
        wCtx.arc(m.x * cw, m.y * ch, m.r, 0, Math.PI * 2);
        wCtx.fillStyle = isDarkTheme
          ? (m.phase % 2 > 1 ? `rgba(56, 189, 248, ${alpha.toFixed(2)})` : `rgba(251, 191, 36, ${alpha.toFixed(2)})`)
          : `rgba(180, 118, 42, ${(alpha * 0.65).toFixed(2)})`;
        wCtx.fill();
      }
    };
  }

  // Main Single Visibility-Gated rAF Loop (0% CPU when scrolled off-screen or tab hidden)
  let lastTime = performance.now();
  let isHeroVisible = true;
  let heroRafId = 0;

  function ensureHeroLoop() {
    if (disposed || !root.isConnected) return;
    if (!heroRafId && !document.hidden && (isHeroVisible || isDetailOpen)) {
      lastTime = performance.now();
      heroRafId = requestAnimationFrame(tick);
    }
  }

  const heroObserver = new IntersectionObserver((entries) => {
    isHeroVisible = entries.some((e) => e.isIntersecting);
    if (isHeroVisible) {
      syncHeroRect();
      ensureHeroLoop();
    }
  }, { threshold: 0.02 });
  heroObserver.observe(root);

  const onVisibilityChange = () => {
    if (!document.hidden) {
      ensureHeroLoop();
      if (!isDetailOpen) syncFromServer(false);
    }
  };
  document.addEventListener('visibilitychange', onVisibilityChange);

  window.LibraryHub?.onCleanup?.(() => {
    disposed = true;
    if (heroRafId) { cancelAnimationFrame(heroRafId); heroRafId = 0; }
    clearTimeout(wheelTimer);
    clearTimeout(initialSyncTimer);
    clearInterval(syncTimer);
    try { catalogChannel?.close(); } catch { /* ignore */ }
    themeObserver.disconnect();
    heroObserver.disconnect();
    window.removeEventListener('resize', syncMeasurements);
    window.removeEventListener('scroll', syncHeroRect);
    window.removeEventListener('pointermove', onWindowPointerMove);
    window.removeEventListener('pointerup', onWindowPointerUp);
    window.removeEventListener('keydown', onWindowKeyDown);
    window.removeEventListener('focus', onWindowFocus);
    if (cleanupResizeWebgl) window.removeEventListener('resize', cleanupResizeWebgl);
    document.removeEventListener('visibilitychange', onVisibilityChange);
  });

  function tick(now) {
    heroRafId = 0;
    if (disposed || !root.isConnected || document.hidden || (!isHeroVisible && !isDetailOpen)) {
      lastTime = now;
      return;
    }
    heroRafId = requestAnimationFrame(tick);

    const dt = Math.min(0.05, Math.max(0.001, (now - lastTime) / 1000));
    lastTime = now;

    // 1. Spring physics
    const kSpring = isDragging ? 18 : 5.2;
    if (reducedMotion) {
      s = T;
    } else {
      s += (T - s) * (1 - Math.exp(-kSpring * dt));
    }

    // Wrap loops cleanly without drift
    if (TOTAL > 0 && Math.abs(s) > TOTAL * 2) {
      const shift = Math.round(s / N) * N;
      s -= shift;
      T -= shift;
    }

    // 2. Active book detection & masked caption swap
    const rounded = N > 0 ? ((Math.round(s) % N) + N) % N : 0;
    if (rounded !== activeBookIdx) {
      const dir = T >= s ? 1 : -1;
      activeBookIdx = rounded;
      updateCaption(activeBookIdx, dir);
    }

    // 3. Cover tilt (uses cached hero bounds — zero getBoundingClientRect reflows)
    const shelfCy = heroTop + heroHeight * 0.41;
    const W = heroWidth;
    const onActiveCover =
      !isDetailOpen &&
      Math.abs(T - s) < 0.3 &&
      Math.abs(mouseX - (heroLeft + W / 2)) < 0.55 * d &&
      Math.abs(mouseY - shelfCy) < 0.55 * H;

    const targetTiltY = onActiveCover
      ? ((mouseX - (heroLeft + W / 2)) / (0.55 * d)) * 8
      : ((mouseX - (heroLeft + W / 2)) / Math.max(1, W)) * 4;
    const targetTiltX = onActiveCover ? -((mouseY - shelfCy) / (H / 2)) * 5 : 0;

    const tiltAlpha = reducedMotion ? 1 : 1 - Math.exp(-7 * dt);
    tiltX += (targetTiltX - tiltX) * tiltAlpha;
    tiltY += (targetTiltY - tiltY) * tiltAlpha;

    // 4. Per-tape 3D positioning along receding bowl arc
    for (const t of tapes) {
      const r = rel(t.v, s);
      const u = F(r);
      if (Math.abs(u) > U * 1.95) {
        if (t.visible) {
          t.el.style.display = 'none';
          t.visible = false;
        }
        continue;
      }
      if (!t.visible) {
        t.el.style.display = 'block';
        t.visible = true;
      }

      const o = smoothstep(Math.max(0, 1 - Math.abs(r)));
      const sc = scl(u);
      const k = 1 / sc;

      const isHoverTarget = hoveredTape === t && Math.abs(r) > 0.5 && !isDetailOpen;
      const liftAlpha = reducedMotion ? 1 : 1 - Math.exp(-12 * dt);
      t.lift += ((isHoverTarget ? 1 : 0) - t.lift) * liftAlpha;

      const z = P * (1 - k) + o * H * 0.1;
      const x = xsc(u) * k;
      const y = (H * 0.5 * (1 - sc) * 0.42 + o * H * 0.012 - t.lift * H * 0.05) * k;
      const rotY = (u >= 0 ? 1 : -1) * Math.min(1, Math.abs(u) / U) * 26 * (1 - o) - 90 * o + tiltY * o;
      const rotX = tiltX * o;

      t.el.style.transform = `translate3d(${x.toFixed(2)}px, ${y.toFixed(2)}px, ${z.toFixed(2)}px) rotateX(${rotX.toFixed(2)}deg) rotateY(${rotY.toFixed(2)}deg)`;
      t.el.style.zIndex = String(Math.round(3000 + z));

      const spShade = Math.min(0.6, o * 0.55 + (1 - sc) * 0.32);
      const cvShade = (1 - o) * 0.82;
      t.spEl.style.setProperty('--shade', spShade.toFixed(3));
      t.cvEl.style.setProperty('--shade', cvShade.toFixed(3));
    }

    // 5. Play ring placement & scale (uses cached cyPct — zero getComputedStyle reflows)
    if (playRing) {
      const ringScale = isDetailOpen ? 0 : smoothstep(Math.max(0, 1 - Math.abs(T - s) * 3));
      const ringLeft = W / 2 - d / 2 - 6;
      const ringTop = heroHeight * (cyPct / 100) + 0.36 * H;
      playRing.style.left = `${ringLeft.toFixed(1)}px`;
      playRing.style.top = `${ringTop.toFixed(1)}px`;
      playRing.style.transform = `translate(-50%, -50%) scale(${ringScale.toFixed(3)})`;
      playRing.style.pointerEvents = ringScale > 0.5 ? 'auto' : 'none';
    }

    // 6. Timeline dot interpolation
    if (timelineDot && N > 0) {
      const fIdx0 = ((Math.floor(s) % N) + N) % N;
      const fIdx1 = (fIdx0 + 1) % N;
      const frac = s - Math.floor(s);
      const y0 = books[fIdx0].year > 0 ? books[fIdx0].year : maxYear;
      const y1 = books[fIdx1].year > 0 ? books[fIdx1].year : maxYear;
      const interpYear = Math.abs(y1 - y0) > yearSpan * 0.5
        ? (frac < 0.5 ? y0 : y1)
        : y0 + (y1 - y0) * frac;

      if (Math.abs(interpYear - timelineYear) > 6 || reducedMotion) {
        timelineYear = interpYear;
      } else {
        timelineYear += (interpYear - timelineYear) * (1 - Math.exp(-14 * dt));
      }
      const pct = Math.max(0, Math.min(100, ((timelineYear - minYear) / yearSpan) * 100));
      timelineDot.style.left = `${pct.toFixed(2)}%`;
    }

    // 7. Custom cursor smoothing & state (uses pointermove target — zero elementFromPoint hit-testing)
    if (cursor && isFinePointer && root.classList.contains('is-cursor-active')) {
      const cAlpha = 1 - Math.exp(-16 * dt);
      cursorX += (mouseX - cursorX) * cAlpha;
      cursorY += (mouseY - cursorY) * cAlpha;
      cursor.style.transform = `translate3d(${cursorX.toFixed(1)}px, ${cursorY.toFixed(1)}px, 0)`;

      const elAt = hoveredTarget instanceof Element ? hoveredTarget : null;
      const overCover = !!elAt?.closest('.vhs-cv') && Math.abs(T - s) < 0.3 && !isDetailOpen;
      const overSpine = !!elAt?.closest('.vhs-sp') && !overCover && !isDetailOpen;
      const overBtn = !!elAt?.closest('button, a, .vhs-timeline, .vhs-play-ring');

      cursor.classList.toggle('open', overCover);
      cursor.classList.toggle('spine', overSpine && !overBtn);
      cursor.classList.toggle('btn', overBtn && !overCover);
    }

    // 8. Merged ambient particle field & FPS telemetry
    renderMotesFrame?.(now);
  }

  // Magnetic Hover Micro-Interactions on Hero Controls
  if (isFinePointer && !reducedMotion) {
    document.querySelectorAll('[data-magnetic], .vhs-arrow, .vhs-play-ring').forEach((el) => {
      el.addEventListener('pointermove', (e) => {
        const r = el.getBoundingClientRect();
        const dx = (e.clientX - (r.left + r.width / 2)) * 0.26;
        const dy = (e.clientY - (r.top + r.height / 2)) * 0.26;
        el.style.transform = el.classList.contains('vhs-arrow')
          ? `translate(${dx.toFixed(1)}px, calc(-50% + ${dy.toFixed(1)}px))`
          : `translate3d(${dx.toFixed(1)}px, ${dy.toFixed(1)}px, 0)`;
      });
      el.addEventListener('pointerleave', () => {
        el.style.transform = '';
      });
    });
  }

  ensureHeroLoop();
})();
