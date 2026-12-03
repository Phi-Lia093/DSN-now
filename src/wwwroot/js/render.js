/* DSN Now Wallpaper — DOM rendering (keyed, incremental) */
window.DSN = window.DSN || {};
(function (DSN) {
  'use strict';

  const F = DSN.format;
  const P = DSN.parse;

  const STATUS_LABEL = {
    loading: 'Connecting',
    live: 'Live',
    stale: 'Stale',
    offline: 'Offline',
  };

  const ART = {
    '70M': 'dish-70',
    '34MHEF': 'dish-34HEF',
    '34M': 'dish-34',
  };

  const dishNodes = new Map(); // "site:dish" -> refs
  const stationNodes = new Map(); // siteId -> refs
  let refs = {};
  let lastPanelHtml = '';

  function artFor(type) {
    return ART[type] || 'dish-34';
  }

  function createDish(site, meta) {
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'dish';
    btn.dataset.site = site.id;
    btn.dataset.dish = meta.name;
    btn.dataset.type = meta.type;
    btn.title = `${meta.friendlyName} · ${site.name}`;
    btn.setAttribute('aria-label', `${meta.friendlyName}, ${site.name}`);

    const acr = document.createElement('span');
    acr.className = 'dish-acr';
    acr.textContent = '—';

    const wrap = document.createElement('span');
    wrap.className = 'dish-art-wrap';

    const sigs = document.createElement('span');
    sigs.className = 'sigs';

    const base = artFor(meta.type);
    const blue = document.createElement('img');
    blue.className = 'dish-art blue';
    blue.src = `assets/dishes/${base}-blue.png`;
    blue.alt = '';
    blue.draggable = false;

    const white = document.createElement('img');
    white.className = 'dish-art white';
    white.src = `assets/dishes/${base}-white.png`;
    white.alt = '';
    white.draggable = false;

    const num = document.createElement('span');
    num.className = 'dish-num';
    num.textContent = String(meta.number).padStart(2, '0');

    wrap.append(sigs, blue, white);
    btn.append(acr, wrap, num);

    return { btn, acr, sigs, num, sigKey: '' };
  }

  function createStation(site) {
    const station = document.createElement('div');
    station.className = 'station';
    station.dataset.site = site.id;

    const head = document.createElement('div');
    head.className = 'station-head';
    head.innerHTML = `
      <div class="station-line">
        <img class="station-flag" src="assets/flags/flag_${F.esc(site.id)}.png" alt="">
        <span class="station-name">${F.esc(site.name.toUpperCase())}</span>
      </div>
      <div class="station-time"><span class="st-day">—</span><span class="st-clock">--:--</span></div>
      <div class="station-count">—</div>`;

    const dishes = document.createElement('div');
    dishes.className = 'dishes';

    site.dishes.forEach((meta) => {
      const node = createDish(site, meta);
      dishNodes.set(`${site.id}:${meta.name}`, node);
      dishes.append(node.btn);
    });

    station.append(head, dishes);
    stationNodes.set(site.id, {
      el: station,
      day: head.querySelector('.st-day'),
      clock: head.querySelector('.st-clock'),
      count: head.querySelector('.station-count'),
    });
    return station;
  }

  function createMeta() {
    const meta = document.createElement('div');
    meta.className = 'deck-meta';
    meta.innerHTML = `
      <div class="legend"><i></i> Active downlink <i class="idle"></i> Idle</div>
      <div class="deck-hint">Click a dish to inspect · click again to cycle targets</div>
      <div class="deck-update">Last update <span id="deckUpdated">—</span></div>`;
    return meta;
  }

  function init(config) {
    const row1 = document.getElementById('deckRow1');
    const row2 = document.getElementById('deckRow2');
    row1.innerHTML = '';
    row2.innerHTML = '';
    dishNodes.clear();
    stationNodes.clear();

    const sites = config.sites;
    sites.slice(0, 2).forEach((site) => row1.append(createStation(site)));
    sites.slice(2).forEach((site) => row2.append(createStation(site)));
    row2.append(createMeta());

    refs = {
      row1,
      row2,
      statusDot: document.getElementById('statusDot'),
      statusText: document.getElementById('statusText'),
      statusUpdated: document.getElementById('statusUpdated'),
      focusChip: document.getElementById('focusChip'),
      focusName: document.getElementById('focusName'),
      focusSub: document.getElementById('focusSub'),
      targetChips: document.getElementById('targetChips'),
      panelBody: document.getElementById('panelBody'),
      panelStatus: document.getElementById('panelStatus'),
      panelSource: document.getElementById('panelSource'),
      deckUpdated: document.getElementById('deckUpdated'),
    };
    lastPanelHtml = '';
  }

  function feedDish(state, siteId, dishName) {
    if (!state.feed) return null;
    const site = state.feed.sites.find((s) => s.id === siteId);
    if (!site) return null;
    return site.dishes.find((d) => d.name === dishName) || null;
  }

  function targetLabel(targets) {
    const real = targets.filter((t) => !t.isPlaceholder);
    if (!real.length) {
      return targets.length ? { text: 'DSN', more: 0 } : { text: '—', more: 0 };
    }
    return { text: real[0].acronym, more: real.length - 1 };
  }

  function paintDish(node, dish, selected) {
    const label = targetLabel(dish.targets);
    if (node.acr.dataset.label !== `${label.text}|${label.more}`) {
      node.acr.dataset.label = `${label.text}|${label.more}`;
      node.acr.innerHTML = F.esc(label.text) + (label.more > 0 ? `<span class="more">+${label.more}</span>` : '');
    }

    const isActive = dish.targets.some((t) => !t.isPlaceholder);
    node.btn.classList.toggle('is-idle', !isActive);
    node.btn.classList.toggle('is-selected', selected);
    node.btn.setAttribute('aria-pressed', selected ? 'true' : 'false');
    node.acr.classList.toggle('is-idle', !isActive);

    const up = dish.up.filter((s) => s.active).slice(0, 2);
    const down = dish.down.filter((s) => s.active).slice(0, 2);
    const key = `${up.length}:${down.length}`;
    if (node.sigKey !== key) {
      node.sigKey = key;
      let html = '';
      down.forEach(() => {
        html += '<img class="sig down blue" src="assets/signals/data_in.gif" alt="">'
          + '<img class="sig down white" src="assets/signals/data_in_selected.gif" alt="">';
      });
      up.forEach(() => {
        html += '<img class="sig up blue" src="assets/signals/data_out.gif" alt="">'
          + '<img class="sig up white" src="assets/signals/data_out_selected.gif" alt="">';
      });
      node.sigs.innerHTML = html;
    }
  }

  function modeLabel(dish) {
    const modes = [];
    if (dish.mspa) modes.push('MSPA');
    if (dish.array) modes.push('ARRAY');
    if (dish.ddor) modes.push('DDOR');
    return modes.length ? modes.join(' · ') : '-';
  }

  function rangeOf(target) {
    if (!target) return '-';
    const values = [parseFloat(target.uplegRange), parseFloat(target.downlegRange)]
      .filter((v) => isFinite(v) && v >= 0);
    if (!values.length) return '-';
    const avg = values.reduce((a, b) => a + b, 0) / values.length;
    return F.distanceToString(avg);
  }

  function signalSource(signal, config) {
    const meta = config.spacecraft[(signal.spacecraft || '').toLowerCase()];
    return meta ? meta.friendlyName : (signal.spacecraft || '-');
  }

  function row(k, v, extraClass) {
    return `<div class="row"><span class="k">${F.esc(k)}</span>`
      + `<span class="v${extraClass ? ' ' + extraClass : ''}">${v}</span></div>`;
  }

  function field(k, v, extraClass) {
    return `<div class="row"><span class="k">${F.esc(k)}</span>`
      + `<span class="v${extraClass ? ' ' + extraClass : ''}">${v}</span></div>`;
  }

  function signalHtml(signal, config, direction) {
    const source = F.esc(signalSource(signal, config).toUpperCase());
    const band = signal.band ? `<b>${F.esc(signal.band)}</b>` : '-';
    if (direction === 'up') {
      return `<div class="signal-block">
        ${row('SOURCE', source)}
        <div class="grid2">
          ${field('FREQUENCY BAND', band)}
          ${field('POWER TRANSMITTED', F.powerUpToString(signal.power))}
        </div>
      </div>`;
    }
    return `<div class="signal-block">
      ${row('SOURCE', source)}
      <div class="grid2">
        ${field('FREQUENCY BAND', band)}
        ${field('DATA RATE', F.dataRateToString(signal.dataRate))}
      </div>
      ${row('POWER RECEIVED', F.powerDownToHtml(signal.power))}
    </div>`;
  }

  function panelHtml(state, detail) {
    const { site, dish, target } = detail;
    if (!dish) {
      return `<div class="panel-empty">No antenna selected
        <span class="hint">Click any dish in the station deck to inspect its link.</span></div>`;
    }

    const activeUp = P.activeSignals(dish, target, 'up');
    const activeDown = P.activeSignals(dish, target, 'down');
    const hasAnySignal = activeUp.length || activeDown.length;
    let html = '';

    if (target && !target.isPlaceholder) {
      html += `<section class="block"><h2>SPACECRAFT</h2>
        ${row('NAME', F.esc(target.friendlyName) + (target.known ? '' : ' <small>(unmapped)</small>'))}
        ${row('RANGE', rangeOf(target))}
        ${row('ROUND-TRIP LIGHT TIME', F.lightTimeToString(target.rtlt))}
      </section>`;
    }

    html += `<section class="block"><h2>ANTENNA</h2>
      ${row('NAME', F.esc(dish.friendlyName))}
      ${row('ACTIVITY', F.esc(dish.activity || '-'))}
      <div class="grid2">
        ${field('AZIMUTH', F.angleToString(dish.az))}
        ${field('ELEVATION', F.angleToString(dish.el))}
      </div>
      <div class="grid2">
        ${field('WIND SPEED', F.speedToString(dish.wind))}
        ${field('MODE', F.esc(modeLabel(dish)))}
      </div>
    </section>`;

    if (!hasAnySignal) {
      html += `<section class="block"><h2>NO SIGNALS</h2>
        ${row('STATUS', 'Setup / Teardown / Tracking', 'is-dim')}
      </section>`;
    } else {
      html += `<section class="block"><h2>UP SIGNAL</h2>
        ${activeUp.length
          ? activeUp.map((s) => signalHtml(s, state.config, 'up')).join('')
          : row('STATUS', 'No active uplink', 'is-dim')}
      </section>`;
      html += `<section class="block"><h2>DOWN SIGNAL</h2>
        ${activeDown.length
          ? activeDown.map((s) => signalHtml(s, state.config, 'down')).join('')
          : row('STATUS', 'No active downlink', 'is-dim')}
      </section>`;
    }

    html += signalStrip(!!hasAnySignal);
    return html;
  }

  function signalStrip(active) {
    return `<div class="signal-strip">
      <svg class="wave" viewBox="0 0 260 26" preserveAspectRatio="none" aria-hidden="true">
        <path d="M0 13 L14 13 L20 4 L27 22 L34 8 L41 18 L48 13 L70 13 L78 6 L86 20 L94 10 L102 16 L110 13 L150 13 L158 5 L166 21 L174 9 L182 17 L190 13 L230 13 L238 7 L246 19 L254 13 L260 13"/>
      </svg>
      <span class="label">${active ? 'Signal lock' : 'No signal'}</span>
    </div>`;
  }

  function renderPanel(state, detail) {
    const { site, dish, target } = detail;

    if (!dish) {
      refs.focusChip.textContent = '—';
      refs.focusName.textContent = 'No selection';
      refs.focusSub.textContent = 'Waiting for DSN telemetry';
      refs.targetChips.innerHTML = '';
    } else {
      const chip = target && !target.isPlaceholder ? target.acronym : 'NO LINK';
      refs.focusChip.textContent = chip;
      refs.focusName.textContent = target && !target.isPlaceholder
        ? target.friendlyName
        : `${dish.friendlyName} · No active link`;
      const band = (P.activeSignals(dish, target, 'down')[0] || {}).band
        || (P.activeSignals(dish, target, 'up')[0] || {}).band || '';
      refs.focusSub.textContent = [site ? site.name : '', dish.friendlyName, band ? `${band} band` : '']
        .filter(Boolean).join(' · ');

      if (dish.targets.length > 1) {
        refs.targetChips.innerHTML = dish.targets.map((t) => (
          `<button type="button" class="target-chip${t.name === (target || {}).name ? ' is-selected' : ''}" `
          + `data-target="${F.esc(t.name)}">${F.esc(t.acronym)}</button>`
        )).join('');
      } else {
        refs.targetChips.innerHTML = '';
      }
    }

    const html = panelHtml(state, detail);
    if (html !== lastPanelHtml) {
      refs.panelBody.innerHTML = html;
      lastPanelHtml = html;
    }
  }

  function render(state) {
    const detail = DSN.store.selectionDetail();
    const selectedKey = detail.dish && detail.site ? `${detail.site.id}:${detail.dish.name}` : '';

    state.config.sites.forEach((site) => {
      const station = stationNodes.get(site.id);
      if (station) {
        station.day.textContent = F.siteDay(new Date(), site.id);
        station.clock.textContent = F.siteClock(new Date(), site.id);
        const feedSite = state.feed && state.feed.sites.find((s) => s.id === site.id);
        const activeCount = feedSite
          ? feedSite.dishes.filter((d) => d.targets.some((t) => !t.isPlaceholder)).length
          : 0;
        station.count.textContent = `${activeCount} / ${site.dishes.length} active`;
      }

      site.dishes.forEach((meta) => {
        const node = dishNodes.get(`${site.id}:${meta.name}`);
        if (!node) return;
        const dish = feedDish(state, site.id, meta.name) || {
          targets: [], up: [], down: [], az: null, el: null, wind: null,
          activity: '', mspa: false, array: false, ddor: false,
          name: meta.name, number: meta.number, type: meta.type, friendlyName: meta.friendlyName,
        };
        paintDish(node, dish, `${site.id}:${meta.name}` === selectedKey);
      });
    });

    const activeLinks = state.feed
      ? state.feed.sites.reduce((total, s) => total
        + s.dishes.filter((d) => d.targets.some((t) => !t.isPlaceholder)).length, 0)
      : 0;

    document.body.dataset.status = state.status;
    refs.statusText.textContent = STATUS_LABEL[state.status] || state.status;
    refs.statusUpdated.textContent = state.feed
      ? F.utcStamp(state.feed.timestamp)
      : '—';
    if (refs.deckUpdated) {
      refs.deckUpdated.textContent = state.feed
        ? `${F.utcShort(state.feed.timestamp)} · ${activeLinks} links`
        : '—';
    }
    refs.panelStatus.textContent = state.feed
      ? `${STATUS_LABEL[state.status] || state.status} · ${Math.round(state.interval / 1000)}s`
      : (STATUS_LABEL[state.status] || state.status);
    refs.panelSource.textContent = 'Data: NASA / JPL-Caltech DSN';

    renderPanel(state, detail);
  }

  DSN.render = { init, render };
})(window.DSN);
