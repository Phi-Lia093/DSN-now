/* DSN Now Wallpaper — network layer */
window.DSN = window.DSN || {};
(function (DSN) {
  'use strict';

  const FEED_URL = 'https://eyes.nasa.gov/dsn/data/dsn.xml';
  const CONFIG_URL = 'https://eyes.nasa.gov/apps/dsn-now/config.xml';
  const FEED_CACHE_KEY = 'dsnwallpaper.feed.v1';
  const CONFIG_CACHE_KEY = 'dsnwallpaper.config.v1';

  async function getText(url, timeoutMs) {
    const limit = timeoutMs || 8000;
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), limit);
    try {
      const res = await fetch(url, {
        cache: 'no-store',
        signal: controller.signal,
        headers: { Accept: 'text/xml, application/xml;q=0.9, */*;q=0.8' },
      });
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      return await res.text();
    } finally {
      clearTimeout(timer);
    }
  }

  /** Same cache-buster the official page uses (CDN sends max-age=3600). */
  function fetchFeed() {
    const bucket = Math.floor(Date.now() / 5000);
    return getText(`${FEED_URL}?r=${bucket}`);
  }

  function fetchConfig() {
    return getText(`${CONFIG_URL}?r=${Math.floor(Date.now() / 3600000)}`, 10000);
  }

  function readCache(key) {
    try {
      const raw = localStorage.getItem(key);
      return raw ? JSON.parse(raw) : null;
    } catch (e) {
      return null;
    }
  }

  function writeCache(key, value) {
    try {
      localStorage.setItem(key, JSON.stringify(value));
    } catch (e) {
      /* private mode / quota — non fatal */
    }
  }

  DSN.api = {
    FEED_URL,
    CONFIG_URL,
    getText,
    fetchFeed,
    fetchConfig,
    readFeedCache: () => readCache(FEED_CACHE_KEY),
    writeFeedCache: (feed) => writeCache(FEED_CACHE_KEY, feed),
    readConfigCache: () => readCache(CONFIG_CACHE_KEY),
    writeConfigCache: (cfg) => writeCache(CONFIG_CACHE_KEY, cfg),
  };
})(window.DSN);
