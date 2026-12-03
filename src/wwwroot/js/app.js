/* DSN Now Wallpaper — bootstrap, polling, interaction, Lively hooks */
window.DSN = window.DSN || {};
(function (DSN) {
  'use strict';

  const store = DSN.store;
  const state = store.getState();
  let timer = null;
  let booted = false;
  const isDemo = /(?:^|[?&])demo=1(?:&|$)/.test(window.location.search);

  function configSignature(cfg) {
    return cfg.sites.map((s) => `${s.id}:${s.dishes.map((d) => d.name).join(',')}`).join('|');
  }

  function applyConfig(cfg, rebuild) {
    if (!cfg) return;
    const changed = configSignature(cfg) !== configSignature(state.config);
    store.setConfig(cfg);
    if ((changed || rebuild) && booted) {
      DSN.render.init(state.config);
      DSN.render.render(state);
    }
  }

  async function syncRemoteConfig() {
    const cached = DSN.api.readConfigCache();
    if (cached && cached.sites && cached.sites.length) {
      try {
        const cfg = DSN.parse.normalizeConfig(cached);
        if (cfg.sites.length) applyConfig(cfg, false);
      } catch (e) { /* ignore corrupt cache */ }
    }
    try {
      const xml = await DSN.api.fetchConfig();
      const cfg = DSN.parse.parseConfigXml(xml);
      if (!cfg) return;
      DSN.api.writeConfigCache(cfg);
      applyConfig(cfg, false);
    } catch (e) {
      /* config is static; the bundled snapshot is enough */
    }
  }

  function schedule(ms) {
    clearTimeout(timer);
    timer = setTimeout(tick, ms);
  }

  function postToNative(message) {
    try {
      if (window.chrome && window.chrome.webview && window.chrome.webview.postMessage) {
        window.chrome.webview.postMessage(message);
      }
    } catch (e) {
      /* not running inside the native shell */
    }
  }

  let hitmapTimer = null;
  function publishHitmap() {
    if (!(window.chrome && window.chrome.webview)) return;
    clearTimeout(hitmapTimer);
    hitmapTimer = setTimeout(() => {
      const rects = Array.from(document.querySelectorAll('.dish, .target-chip'))
        .map((el) => {
          const r = el.getBoundingClientRect();
          return { x: r.left, y: r.top, w: r.width, h: r.height };
        })
        .filter((r) => r.w > 0 && r.h > 0);
      postToNative({ type: 'hitmap', rects });
    }, 60);
  }

  async function tick() {
    store.markAttempt();
    try {
      const xml = await DSN.api.fetchFeed();
      const feed = DSN.parse.parseFeed(xml, state.config);
      store.setFeed(feed);
      schedule(state.interval);
    } catch (e) {
      store.markFailure(e);
      const backoff = Math.min(60000, state.interval * Math.pow(2, Math.min(state.fails, 4)));
      schedule(backoff);
    }
  }

  function bindInteraction() {
    document.addEventListener('click', (event) => {
      const chip = event.target.closest('.target-chip');
      if (chip) {
        const sel = state.selected;
        store.select(sel.siteId, sel.dishName, chip.dataset.target);
        const next = store.getState().selected;
        postToNative({ type: 'selection', site: next.siteId, dish: next.dishName, target: next.targetName });
        return;
      }
      const dish = event.target.closest('.dish');
      if (dish) {
        store.selectOrCycle(dish.dataset.site, dish.dataset.dish);
        const sel = store.getState().selected;
        postToNative({ type: 'selection', site: sel.siteId, dish: sel.dishName, target: sel.targetName });
      }
    });

    document.addEventListener('keydown', (event) => {
      if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
      if (!state.feed) return;
      const links = [];
      state.feed.sites.forEach((site) => {
        site.dishes.forEach((dish) => {
          if (dish.targets.some((t) => !t.isPlaceholder)) {
            links.push({ siteId: site.id, dishName: dish.name });
          }
        });
      });
      if (!links.length) return;
      let idx = links.findIndex((l) => l.siteId === state.selected.siteId && l.dishName === state.selected.dishName);
      idx = (idx + (event.key === 'ArrowRight' ? 1 : -1) + links.length) % links.length;
      store.select(links[idx].siteId, links[idx].dishName);
    });

    document.addEventListener('visibilitychange', () => {
      // Lively may pause/occlude the wallpaper; keep the data timer alive and
      // refresh the freshness badge whenever we become visible again.
      if (!document.hidden) store.refreshStatus();
    });
  }

  function bindLively() {
    window.livelyPropertyListener = function (name, value) {
      if (name === 'pollInterval') {
        const seconds = Math.max(5, Math.min(60, Number(value) || 5));
        store.setIntervalMs(seconds * 1000);
        DSN.render.render(state);
        schedule(state.interval);
      } else if (name === 'showSignals') {
        document.body.classList.toggle('no-signals', !value);
      } else if (name === 'showOrbits') {
        document.body.classList.toggle('no-orbits', !value);
      }
    };
  }

  async function boot() {
    DSN.render.init(state.config);
    store.subscribe(() => {
      DSN.render.render(state);
      publishHitmap();
    });
    bindInteraction();
    bindLively();
    window.addEventListener('resize', publishHitmap);

    if (isDemo && window.DSN_DEMO_FEED) {
      store.setFeed(window.DSN_DEMO_FEED, false);
      const demo = store.getState();
      const targetSite = demo.feed.sites.find((s) => s.id === 'cdscc');
      const targetDish = targetSite && targetSite.dishes.find((d) => d.name === 'DSS35');
      if (targetDish && targetDish.targets.length) {
        store.select('cdscc', 'DSS35', targetDish.targets[0].name);
      }
      DSN.render.render(state);
      document.body.classList.add('is-demo');
      publishHitmap();
      if (/[?&]probe=1/.test(window.location.search)) {
        const rects = {};
        ['.panel', '.panel-body', '.panel-foot', '.deck', '.deck-row', '.station'].forEach((sel) => {
          const el = document.querySelector(sel);
          if (el) {
            const r = el.getBoundingClientRect();
            rects[sel] = [Math.round(r.top), Math.round(r.bottom), Math.round(r.height)];
          }
        });
        ['SPACECRAFT', 'ANTENNA', 'UP SIGNAL', 'DOWN SIGNAL'].forEach((name) => {
          const h2 = Array.from(document.querySelectorAll('.block h2')).find((el) => el.textContent === name);
          if (h2) {
            const r = h2.parentElement.getBoundingClientRect();
            rects[name] = [Math.round(r.top), Math.round(r.bottom), Math.round(r.height)];
          }
        });
        ['ACTIVITY', 'AZIMUTH', 'RANGE'].forEach((name) => {
          const k = Array.from(document.querySelectorAll('.row .k')).find((el) => el.textContent === name);
          if (k) {
            const row = k.parentElement;
            const r = row.getBoundingClientRect();
            const v = row.querySelector('.v');
            const cs = v ? getComputedStyle(v) : null;
            rects[name] = {
              rect: [Math.round(r.top), Math.round(r.bottom), Math.round(r.height)],
              value: v ? [Math.round(v.getBoundingClientRect().top), Math.round(v.getBoundingClientRect().bottom)] : null,
              font: cs ? cs.fontSize : null,
              lh: cs ? cs.lineHeight : null,
            };
          }
        });
        document.body.dataset.probe = JSON.stringify(rects);
      }
      window.__DSN_DEBUG = { demo: true, store, state: () => state };
      return;
    }

    const hadCache = store.loadCachedFeed();
    DSN.render.render(state);
    publishHitmap();

    booted = true;
    syncRemoteConfig();

    if (!hadCache) schedule(0);
    else schedule(state.interval);

    setInterval(() => {
      if (state.feed) store.refreshStatus();
    }, 15000);

    // exposed for debugging / headless verification only
    window.__DSN_DEBUG = { store, state: () => state, hadCache };
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot);
  } else {
    boot();
  }

  // Bridge used by the native Windows shell (fullscreen / lock screen pause).
  window.DSN_NATIVE = {
    pause() {
      clearTimeout(timer);
      timer = null;
      document.body.classList.add('is-paused');
    },
    resume() {
      document.body.classList.remove('is-paused');
      if (!timer) tick();
    },
  };
})(window.DSN);
