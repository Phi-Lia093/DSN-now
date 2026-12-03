/* DSN Now Wallpaper — single source of truth */
window.DSN = window.DSN || {};
(function (DSN) {
  'use strict';

  const STALE_MS = 300000;

  const state = {
    config: DSN.parse.normalizeConfig(window.DSN_CONFIG_SNAPSHOT),
    feed: null,
    selected: { siteId: null, dishName: null, targetName: null },
    status: 'loading',
    fails: 0,
    lastOk: 0,
    lastAttempt: 0,
    interval: 5000,
    remoteConfigApplied: false,
  };

  const listeners = [];
  const emit = () => listeners.forEach((fn) => fn(state));

  function subscribe(fn) {
    listeners.push(fn);
    return () => {
      const i = listeners.indexOf(fn);
      if (i >= 0) listeners.splice(i, 1);
    };
  }

  function configSignature(cfg) {
    return cfg.sites.map((s) => `${s.id}:${s.dishes.map((d) => d.name).join(',')}`).join('|');
  }

  function findDish(siteId, dishName) {
    const site = state.config.siteMap[siteId];
    if (!site) return null;
    const dish = site.dishMap[dishName];
    if (!dish) return null;
    const feedDish = state.feed
      ? (state.feed.sites.find((s) => s.id === siteId) || { dishes: [] }).dishes.find((d) => d.name === dishName)
      : null;
    return feedDish || null;
  }

  function pickTarget(dish, preferred) {
    if (!dish || !dish.targets.length) return null;
    if (preferred) {
      const hit = dish.targets.find((t) => t.name === preferred);
      if (hit) return hit;
    }
    return dish.targets.find((t) => !t.isPlaceholder) || dish.targets[0];
  }

  function scoreDish(dish) {
    if (!dish) return 0;
    const active = dish.targets.filter((t) => !t.isPlaceholder);
    if (!active.length) return 0;
    const down = dish.down.some((s) => s.active);
    const up = dish.up.some((s) => s.active);
    return (down ? 4 : 0) + (up ? 2 : 0) + 1;
  }

  function pickDefaultSelection() {
    if (!state.feed) return null;
    let best = null;
    let bestScore = -1;
    state.feed.sites.forEach((site) => {
      site.dishes.forEach((dish) => {
        const score = scoreDish(dish);
        if (score > bestScore) {
          bestScore = score;
          best = { siteId: site.id, dish };
        }
      });
    });
    if (!best) return null;
    return {
      siteId: best.siteId,
      dishName: best.dish.name,
      targetName: (pickTarget(best.dish) || {}).name || null,
    };
  }

  function normalizeSelection() {
    const sel = state.selected;
    const dish = findDish(sel.siteId, sel.dishName);
    if (!dish) {
      const next = pickDefaultSelection();
      state.selected = next || { siteId: null, dishName: null, targetName: null };
      return;
    }
    const target = pickTarget(dish, sel.targetName);
    state.selected = {
      siteId: sel.siteId,
      dishName: sel.dishName,
      targetName: target ? target.name : null,
    };
  }

  function setConfig(cfg) {
    if (!cfg || !cfg.sites || !cfg.sites.length) return false;
    const sig = configSignature(cfg);
    if (configSignature(state.config) === sig) {
      state.config = cfg;
      return false;
    }
    state.config = cfg;
    state.remoteConfigApplied = true;
    normalizeSelection();
    emit();
    return true;
  }

  function computeStatus() {
    if (!state.feed) return state.fails >= 3 ? 'offline' : 'loading';
    if (Date.now() - state.feed.timestamp > STALE_MS) return 'stale';
    if (state.fails >= 3) return 'offline';
    return 'live';
  }

  function setFeed(feed, persist) {
    if (!feed || !feed.sites) throw new Error('Invalid feed');
    state.feed = feed;
    state.lastOk = Date.now();
    state.fails = 0;
    normalizeSelection();
    state.status = computeStatus();
    if (persist !== false) DSN.api.writeFeedCache(feed);
    emit();
  }

  function loadCachedFeed() {
    const cached = DSN.api.readFeedCache();
    if (!cached || !cached.sites || !cached.timestamp) return false;
    state.feed = cached;
    state.lastOk = cached.timestamp;
    state.status = computeStatus();
    normalizeSelection();
    emit();
    return true;
  }

  function markFailure(err) {
    state.fails += 1;
    state.lastAttempt = Date.now();
    state.status = computeStatus();
    state.lastError = err ? String(err.message || err) : 'unknown';
    emit();
  }

  function markAttempt() {
    state.lastAttempt = Date.now();
  }

  function refreshStatus() {
    const next = computeStatus();
    if (next !== state.status) {
      state.status = next;
      emit();
    }
  }

  function select(siteId, dishName, targetName) {
    const dish = findDish(siteId, dishName);
    if (!dish) return;
    state.selected = {
      siteId,
      dishName,
      targetName: (pickTarget(dish, targetName) || {}).name || null,
    };
    emit();
  }

  /** clicking the already-selected dish cycles through its targets */
  function selectOrCycle(siteId, dishName) {
    const dish = findDish(siteId, dishName);
    if (!dish) return;
    const same = state.selected.siteId === siteId && state.selected.dishName === dishName;
    if (same && dish.targets.length > 1) {
      const idx = dish.targets.findIndex((t) => t.name === state.selected.targetName);
      const next = dish.targets[(idx + 1) % dish.targets.length];
      state.selected = { siteId, dishName, targetName: next.name };
    } else {
      state.selected = { siteId, dishName, targetName: (pickTarget(dish) || {}).name || null };
    }
    emit();
  }

  function selectionDetail() {
    const sel = state.selected;
    const site = state.config.siteMap[sel.siteId] || null;
    const dish = findDish(sel.siteId, sel.dishName);
    const target = dish ? dish.targets.find((t) => t.name === sel.targetName) || null : null;
    return { site, dish, target };
  }

  function setIntervalMs(ms) {
    const n = Math.max(5000, Math.min(60000, Number(ms) || 5000));
    state.interval = n;
  }

  DSN.store = {
    getState: () => state,
    subscribe,
    setConfig,
    setFeed,
    loadCachedFeed,
    markFailure,
    markAttempt,
    refreshStatus,
    select,
    selectOrCycle,
    selectionDetail,
    setIntervalMs,
    findDish,
    STALE_MS,
  };
})(window.DSN);
