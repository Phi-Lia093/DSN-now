/* DSN Now Wallpaper — value formatting (mirrors the official readout rules) */
window.DSN = window.DSN || {};
(function (DSN) {
  'use strict';

  const SUP = {
    '-': '⁻', '0': '⁰', '1': '¹', '2': '²', '3': '³', '4': '⁴',
    '5': '⁵', '6': '⁶', '7': '⁷', '8': '⁸', '9': '⁹',
  };

  function sup(n) {
    return String(n).split('').map((c) => SUP[c] || c).join('');
  }

  function esc(value) {
    return String(value == null ? '' : value)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;');
  }

  function trimNum(n, digits) {
    if (!isFinite(n)) return '-';
    const fixed = Number(n).toFixed(digits == null ? 2 : digits);
    if (fixed.indexOf('.') === -1) return fixed;
    const trimmed = fixed.replace(/0+$/, '').replace(/\.$/, '');
    return trimmed === '' || trimmed === '-' ? '0' : trimmed;
  }

  function sci(n) {
    if (!isFinite(n) || n === 0) return '0';
    const exp = Math.floor(Math.log10(Math.abs(n)));
    let mant = n / Math.pow(10, exp);
    let e = exp;
    if (Math.abs(mant) >= 10) { mant /= 10; e += 1; }
    return `${mant.toFixed(1)} × 10${sup(e)}`;
  }

  function distanceToString(value) {
    if (value === '' || value == null) return '-';
    const d = parseFloat(value);
    if (!isFinite(d) || d === -1) return '-';
    if (d < 1000) return `${trimNum(d, 2)} km`;
    if (d < 1e6) return `${(d / 1e3).toFixed(2)} thousand km`;
    if (d < 1e9) return `${(d / 1e6).toFixed(2)} million km`;
    if (d < 1e12) return `${(d / 1e9).toFixed(2)} billion km`;
    if (d < 1e15) return `${(d / 1e12).toFixed(2)} trillion km`;
    return '&ge; 1 quadrillion km';
  }

  function lightTimeToString(value) {
    if (value === '' || value == null) return '-';
    const t = parseFloat(value);
    if (!isFinite(t) || t === -1) return '-';
    if (t < 60) return `${trimNum(t, 2)} sec`;
    if (t < 3600) return `${(t / 60).toFixed(2)} minutes`;
    if (t < 86400) return `${(t / 3600).toFixed(2)} hours`;
    if (t < 604800) return `${(t / 86400).toFixed(2)} days`;
    return '&ge; 1 week';
  }

  function dataRateToString(value) {
    if (value === '' || value == null) return '-';
    const r = parseFloat(value);
    if (!isFinite(r)) return '-';
    if (r === 0) return '0 b/sec';
    if (r < 1000) return `${r.toPrecision(4)} b/sec`;
    if (r < 1e6) return `${(r / 1e3).toPrecision(4)} kb/sec`;
    if (r < 1e9) return `${(r / 1e6).toPrecision(4)} Mb/sec`;
    return '&ge; 1 Tb/sec';
  }

  function angleToString(value) {
    if (value === '' || value == null) return '-';
    const n = parseFloat(value);
    return isFinite(n) ? `${trimNum(n, 2)} deg` : '-';
  }

  function speedToString(value) {
    if (value === '' || value == null) return '-';
    const n = parseFloat(value);
    return isFinite(n) ? `${trimNum(n, 2)} km/hr` : '-';
  }

  /** up signal power is kW; down signal power is dBm (official conversion). */
  function powerUpToString(value) {
    if (value === '' || value == null) return '-';
    const n = parseFloat(value);
    return isFinite(n) ? `${trimNum(n, 2)} kW` : '-';
  }

  function powerDownToHtml(value) {
    if (value === '' || value == null) return '-';
    const dbm = parseFloat(value);
    if (!isFinite(dbm)) return '-';
    const kw = Math.pow(10, (dbm - 60) / 10);
    return `${trimNum(dbm, 2)} dBm<span class="sub">(${sci(kw)} kW)</span>`;
  }

  const TZ = {
    gdscc: 'America/Los_Angeles',
    mdscc: 'Europe/Madrid',
    cdscc: 'Australia/Sydney',
  };

  function siteClock(date, siteId) {
    try {
      return new Intl.DateTimeFormat('en-US', {
        hour: 'numeric', minute: '2-digit', hour12: true,
        timeZone: TZ[siteId] || 'UTC',
      }).format(date);
    } catch (e) {
      return '--:--';
    }
  }

  function siteDay(date, siteId) {
    try {
      return new Intl.DateTimeFormat('en-US', {
        month: 'short', day: 'numeric',
        timeZone: TZ[siteId] || 'UTC',
      }).format(date).toUpperCase();
    } catch (e) {
      return '';
    }
  }

  function utcStamp(ts) {
    const d = new Date(ts || Date.now());
    try {
      const parts = new Intl.DateTimeFormat('en-US', {
        month: 'short', day: 'numeric',
        hour: 'numeric', minute: '2-digit', second: '2-digit',
        hour12: true, timeZone: 'UTC',
      }).formatToParts(d);
      const get = (type) => (parts.find((p) => p.type === type) || {}).value || '';
      return `${get('month').toUpperCase()} ${get('day')} · ${get('hour')}:${get('minute')}:${get('second')} ${get('dayPeriod')} UTC`;
    } catch (e) {
      return d.toISOString().slice(11, 19) + ' UTC';
    }
  }

  function utcShort(ts) {
    const d = new Date(ts || Date.now());
    return d.toISOString().slice(11, 19) + ' UTC';
  }

  DSN.format = {
    esc,
    sup,
    sci,
    trimNum,
    distanceToString,
    lightTimeToString,
    dataRateToString,
    angleToString,
    speedToString,
    powerUpToString,
    powerDownToHtml,
    siteClock,
    siteDay,
    utcStamp,
    utcShort,
    TZ,
  };
})(window.DSN);
