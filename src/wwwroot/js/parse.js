/* DSN Now Wallpaper — config + live XML parsing into a stable view model */
window.DSN = window.DSN || {};
(function (DSN) {
  'use strict';

  const PLACEHOLDER_ID = '99';

  function numAttr(node, name) {
    const raw = node.getAttribute(name);
    if (raw == null || raw === '') return null;
    const n = parseFloat(raw);
    return isFinite(n) ? n : null;
  }

  function normalizeSpacecraft(map) {
    const out = {};
    Object.keys(map || {}).forEach((key) => {
      const sc = map[key] || {};
      out[key.toLowerCase()] = {
        friendlyName: sc.friendlyName || key.toUpperCase(),
        acronym: sc.acronym || null,
        thumbnail: !!sc.thumbnail,
      };
    });
    return out;
  }

  function normalizeConfig(raw) {
    const spacecraft = normalizeSpacecraft(raw && raw.spacecraft);
    const sites = ((raw && raw.sites) || []).map((site) => {
      const dishes = (site.dishes || []).map((dish) => {
        const name = dish.name;
        return {
          name,
          number: dish.number || parseInt(name.slice(3), 10),
          type: dish.type || '34M',
          friendlyName: dish.friendlyName || `DSS ${name.slice(3)}`,
        };
      });
      const dishMap = {};
      dishes.forEach((d) => { dishMap[d.name] = d; });
      return {
        id: site.id,
        name: site.name,
        lat: site.lat,
        lon: site.lon,
        dishes,
        dishMap,
      };
    });
    const siteMap = {};
    sites.forEach((s) => { siteMap[s.id] = s; });
    return { sites, siteMap, spacecraft };
  }

  function parseConfigXml(text) {
    const doc = new DOMParser().parseFromString(text, 'text/xml');
    if (!doc || doc.querySelector('parsererror')) return null;
    const root = doc.documentElement;
    if (!root) return null;

    const sites = [];
    const sitesNode = root.querySelector('sites');
    if (sitesNode) {
      Array.from(sitesNode.children).forEach((siteNode) => {
        if (siteNode.tagName !== 'site') return;
        const dishes = [];
        Array.from(siteNode.children).forEach((dishNode) => {
          if (dishNode.tagName !== 'dish') return;
          dishes.push({
            name: dishNode.getAttribute('name'),
            type: dishNode.getAttribute('type') || '34M',
            friendlyName: dishNode.getAttribute('friendlyName') || '',
          });
        });
        sites.push({
          id: siteNode.getAttribute('name'),
          name: siteNode.getAttribute('friendlyName') || siteNode.getAttribute('name'),
          lat: parseFloat(siteNode.getAttribute('latitude') || '0'),
          lon: parseFloat(siteNode.getAttribute('longitude') || '0'),
          dishes,
        });
      });
    }

    const spacecraft = {};
    const mapNode = root.querySelector('spacecraftMap');
    if (mapNode) {
      Array.from(mapNode.children).forEach((scNode) => {
        if (scNode.tagName !== 'spacecraft') return;
        const name = (scNode.getAttribute('name') || '').toLowerCase();
        if (!name) return;
        spacecraft[name] = {
          friendlyName: scNode.getAttribute('friendlyName') || name,
          acronym: scNode.getAttribute('friendlyAcronym') || null,
          thumbnail: scNode.getAttribute('thumbnail') === 'true',
        };
      });
    }
    if (!sites.length) return null;
    return normalizeConfig({ sites, spacecraft });
  }

  function blankDish(meta) {
    return {
      name: meta.name,
      number: meta.number,
      type: meta.type,
      friendlyName: meta.friendlyName,
      az: null,
      el: null,
      wind: null,
      activity: '',
      mspa: false,
      array: false,
      ddor: false,
      targets: [],
      up: [],
      down: [],
    };
  }

  function parseSignal(node) {
    return {
      active: node.getAttribute('active') === 'true',
      signalType: node.getAttribute('signalType') || 'none',
      dataRate: node.getAttribute('dataRate') || '',
      band: node.getAttribute('band') || '',
      power: node.getAttribute('power') || '',
      spacecraft: node.getAttribute('spacecraft') || '',
      spacecraftId: node.getAttribute('spacecraftID') || '',
    };
  }

  function parseTarget(node, spacecraftMap) {
    const name = node.getAttribute('name') || '';
    const id = node.getAttribute('id') || '';
    const meta = spacecraftMap[name.toLowerCase()];
    return {
      name,
      id,
      uplegRange: node.getAttribute('uplegRange') || '',
      downlegRange: node.getAttribute('downlegRange') || '',
      rtlt: node.getAttribute('rtlt') || '',
      friendlyName: meta ? meta.friendlyName : name,
      acronym: meta && meta.acronym ? meta.acronym : name.toUpperCase(),
      known: !!meta,
      isPlaceholder: name.toUpperCase() === 'DSN' || id === PLACEHOLDER_ID,
    };
  }

  /**
   * The feed lists <dish> as a sibling of <station>, so we track the current
   * station while walking the document in order.
   */
  function parseFeed(xmlText, config) {
    const doc = new DOMParser().parseFromString(xmlText, 'text/xml');
    if (!doc || doc.querySelector('parsererror')) throw new Error('Invalid DSN XML');

    const stampNode = doc.querySelector('timestamp');
    const timestamp = parseInt(stampNode ? stampNode.textContent : '0', 10) || 0;

    const parsed = new Map(); // "siteId:dishName" -> dish
    const stationMeta = {};
    let currentSiteId = null;

    Array.from(doc.documentElement.children).forEach((node) => {
      if (node.tagName === 'station') {
        currentSiteId = node.getAttribute('name');
        stationMeta[currentSiteId] = {
          tzoMs: parseFloat(node.getAttribute('timeZoneOffset') || '0') || 0,
        };
        return;
      }
      if (node.tagName !== 'dish' || !currentSiteId) return;

      const site = config.siteMap[currentSiteId];
      if (!site) return;
      const meta = site.dishMap[node.getAttribute('name')];
      if (!meta) return;

      const dish = blankDish(meta);
      dish.az = numAttr(node, 'azimuthAngle');
      dish.el = numAttr(node, 'elevationAngle');
      dish.wind = numAttr(node, 'windSpeed');
      dish.activity = node.getAttribute('activity') || '';
      dish.mspa = node.getAttribute('isMSPA') === 'true';
      dish.array = node.getAttribute('isArray') === 'true';
      dish.ddor = node.getAttribute('isDDOR') === 'true';

      Array.from(node.children).forEach((child) => {
        if (child.tagName === 'upSignal') dish.up.push(parseSignal(child));
        else if (child.tagName === 'downSignal') dish.down.push(parseSignal(child));
        else if (child.tagName === 'target') dish.targets.push(parseTarget(child, config.spacecraft));
      });

      parsed.set(`${currentSiteId}:${dish.name}`, dish);
    });

    const sites = config.sites.map((site) => {
      const meta = stationMeta[site.id] || { tzoMs: 0 };
      return {
        id: site.id,
        name: site.name,
        tzoMs: meta.tzoMs,
        dishes: site.dishes.map((metaDish) => parsed.get(`${site.id}:${metaDish.name}`) || blankDish(metaDish)),
      };
    });

    return { timestamp, sites };
  }

  /** active = a real target is attached (the DSN placeholder is not a link) */
  function isActive(dish) {
    return dish.targets.some((t) => !t.isPlaceholder);
  }

  function activeSignals(dish, target, direction) {
    const list = direction === 'up' ? dish.up : dish.down;
    const name = target ? target.name : null;
    return list.filter((s) => s.active && (name == null || s.spacecraft === name));
  }

  DSN.parse = {
    normalizeConfig,
    parseConfigXml,
    parseFeed,
    isActive,
    activeSignals,
  };
})(window.DSN);
