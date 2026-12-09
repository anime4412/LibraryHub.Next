(() => {
  let revealObserver = null;
  let kpiObserver = null;

  const teardownMotion = () => {
    if (revealObserver) {
      revealObserver.disconnect();
      revealObserver = null;
    }
    if (kpiObserver) {
      kpiObserver.disconnect();
      kpiObserver = null;
    }
  };

  if (!window.__LH_SMOOTH_ANCHOR_BOUND__) {
    window.__LH_SMOOTH_ANCHOR_BOUND__ = true;
    document.addEventListener('click', (e) => {
      const link = e.target.closest('a[href^="#"], a[href^="/#"]');
      if (!link) return;
      const href = link.getAttribute('href') || '';
      const hashIdx = href.indexOf('#');
      if (hashIdx === -1) return;
      if (href.startsWith('/#') && window.location.pathname !== '/') return;
      const id = href.slice(hashIdx + 1);
      const target = id ? document.getElementById(id) : null;
      if (!target) return;
      e.preventDefault();
      target.scrollIntoView({
        behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth',
        block: 'start'
      });
    });
  }

  const initMotion = () => {
    teardownMotion();
    window.LibraryHub?.onCleanup?.(teardownMotion);

    const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (reduced) {
      document.documentElement.classList.add('reduced-motion');
      return;
    }

    // 1. Lightweight GPU-composited reveal on scroll using single IntersectionObserver
    if ('IntersectionObserver' in window) {
      const revealEls = Array.from(document.querySelectorAll(
        '.pp-pillar-item, .category-card, #catalog .book-card, #new-arrivals .book-card, .bento-card, .metric, .pp-community-banner'
      ));
      const vh = window.innerHeight || 900;
      const belowFold = revealEls.filter((el) => el.getBoundingClientRect().top > vh * 0.96);

      if (belowFold.length > 0) {
        belowFold.forEach((el) => {
          el.style.opacity = '0';
          el.style.transform = 'translateY(16px)';
          el.style.transition = 'opacity 0.42s cubic-bezier(0.22, 1, 0.36, 1), transform 0.42s cubic-bezier(0.22, 1, 0.36, 1)';
        });

        revealObserver = new IntersectionObserver((entries) => {
          for (const entry of entries) {
            if (!entry.isIntersecting) continue;
            const el = entry.target;
            el.style.opacity = '1';
            el.style.transform = 'translateY(0)';
            revealObserver?.unobserve(el);
            window.setTimeout(() => {
              if (!el.isConnected) return;
              el.style.transition = '';
              el.style.opacity = '';
              el.style.transform = '';
            }, 460);
          }
        }, { threshold: 0.08 });

        belowFold.forEach((el) => revealObserver.observe(el));
      }
    }

    // 2. Native lightweight KPI numeric count-up (stops immediately on finish)
    const statsWrap = document.querySelector('.hero-stats');
    const statsEls = statsWrap ? Array.from(statsWrap.querySelectorAll('strong')) : [];
    if (statsEls.length) {
      const animateCounters = () => {
        const duration = 680;
        const start = performance.now();
        const items = statsEls.map((el) => {
          if (el.dataset.counted === '1') return null;
          const raw = (el.textContent || '').trim();
          const match = raw.match(/^([\d.,]+)(.*)$/);
          if (!match) return null;
          const num = parseInt(match[1].replace(/[.,]/g, ''), 10);
          if (!Number.isFinite(num) || num <= 0) return null;
          el.dataset.counted = '1';
          return { el, raw, num, suffix: match[2] || '' };
        }).filter(Boolean);

        if (!items.length) return;
        const step = (now) => {
          const p = Math.min(1, (now - start) / duration);
          const eased = 1 - Math.pow(1 - p, 3);
          for (const item of items) {
            item.el.textContent = p >= 1
              ? item.raw
              : `${Math.round(item.num * eased).toLocaleString('vi-VN')}${item.suffix}`;
          }
          if (p < 1) requestAnimationFrame(step);
        };
        requestAnimationFrame(step);
      };

      if ('IntersectionObserver' in window) {
        kpiObserver = new IntersectionObserver((entries) => {
          if (entries.some((e) => e.isIntersecting)) {
            animateCounters();
            kpiObserver?.disconnect();
            kpiObserver = null;
          }
        }, { threshold: 0.25 });
        kpiObserver.observe(statsWrap);
      } else {
        animateCounters();
      }
    }
  };

  if (window.LibraryHub) {
    window.LibraryHub.reinitMotion = initMotion;
  }
  initMotion();
})();
