// Gantt chart: ek lane har server (doctor) ke liye. Canvas pe draw hota hai.
const Gantt = (() => {
    const PRI_COLORS = { 1: '#e5484d', 2: '#3b82f6', 3: '#10b981', 4: '#f59e0b', 5: '#8b5cf6' };
  let data = null, segs = [], rects = [], priorityOn = false;

  const el = id => document.getElementById(id);
  const css = n => getComputedStyle(document.documentElement).getPropertyValue(n).trim();
  const colorOf = s => priorityOn ? (PRI_COLORS[s.priority] || '#8b5cf6') : '#3b82f6';

  function setData(d) {
    data = d;
    priorityOn = d.discipline.startsWith('Priority');
    segs = d.segments.map(s => ({ ...s, priority: d.patients[s.patientId - 1].priority }));
    segs.sort((a, b) => a.start - b.start);
    // Resumed: us patient ka doosra ya baad ka segment
    const seen = new Map();
    for (const s of segs) {
      const n = seen.get(s.patientId) || 0;
      s.resumed = n > 0;
      seen.set(s.patientId, n + 1);
    }
    el('g-win').value = Math.round(Math.min(d.metrics.totalTime, 60) * 100) / 100;
    el('g-pos').value = 0;

    const items = priorityOn
      ? d.byPriority.map(p => [PRI_COLORS[p.priority], 'Priority ' + p.priority + (p.priority === 1 ? ' (highest)' : '')])
      : [['#3b82f6', 'Patient service']];
    el('legend').innerHTML =
      items.map(([c, t]) => `<span><i style="background:${c}"></i>${t}</span>`).join('') +
      '<span><i style="background:repeating-linear-gradient(45deg,#888,#888 2px,#ddd 2px,#ddd 4px)"></i>Interrupted segment</span>' +
      '<span><i style="border:2px dashed #888"></i>Resumed segment</span>' +
      '<span>Gaps = idle time</span>';
    draw();
  }

  function draw() {
    if (!data) return;
    const c = el('gantt');
    const servers = data.metrics.servers;
    const left = 64, top = 8, laneH = 46, bottom = 26;
    const w = c.parentElement.clientWidth;
    const h = top + servers * laneH + bottom;
    const dpr = window.devicePixelRatio || 1;
    c.style.width = w + 'px'; c.style.height = h + 'px';
    c.width = Math.round(w * dpr); c.height = Math.round(h * dpr);
    const ctx = c.getContext('2d');
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.font = '11px system-ui, sans-serif';

    const total = data.metrics.totalTime;
    const win = Math.min(total, Math.max(0.0001, Number(el('g-win').value) || 60));
    const t0 = (Number(el('g-pos').value) / 1000) * Math.max(0, total - win);
    const t1 = t0 + win;
    const X = t => left + ((t - t0) / win) * (w - left - 10);

    // Lanes aur labels
    for (let s = 0; s < servers; s++) {
      const y = top + s * laneH;
      ctx.fillStyle = css('--lane');
      ctx.fillRect(left, y + 2, w - left - 10, laneH - 4);
      ctx.fillStyle = css('--mut');
      ctx.fillText('Doctor ' + (s + 1), 8, y + laneH / 2 + 4);
    }

    // Time axis
    ctx.strokeStyle = css('--grid'); ctx.fillStyle = css('--mut');
    for (let i = 0; i <= 6; i++) {
      const t = t0 + (win * i) / 6, x = X(t);
      ctx.beginPath(); ctx.moveTo(x, top); ctx.lineTo(x, top + servers * laneH); ctx.stroke();
      ctx.fillText(t.toFixed(1), x - 12, top + servers * laneH + 16);
    }

    // Segments
    rects = [];
    for (const s of segs) {
      if (s.end < t0 || s.start > t1) continue;
      const a = X(Math.max(s.start, t0)), b = X(Math.min(s.end, t1));
      const y = top + (s.server - 1) * laneH + 6, hh = laneH - 12, ww = Math.max(1.5, b - a);
      ctx.fillStyle = colorOf(s);
      ctx.fillRect(a, y, ww, hh);
      if (s.interrupted) {
        ctx.save();
        ctx.beginPath(); ctx.rect(a, y, ww, hh); ctx.clip();
        ctx.strokeStyle = 'rgba(255,255,255,0.65)'; ctx.lineWidth = 2;
        for (let x = a - hh; x < a + ww; x += 7) {
          ctx.beginPath(); ctx.moveTo(x, y + hh); ctx.lineTo(x + hh, y); ctx.stroke();
        }
        ctx.restore();
      }
      if (s.resumed) {
        ctx.save();
        ctx.strokeStyle = css('--fg'); ctx.lineWidth = 1.5; ctx.setLineDash([4, 3]);
        ctx.strokeRect(a + 0.75, y + 0.75, Math.max(0, ww - 1.5), hh - 1.5);
        ctx.restore();
      }
      if (ww > 26) {
        ctx.fillStyle = '#fff';
        ctx.fillText('P' + s.patientId, a + 4, y + hh / 2 + 4);
      }
      rects.push({ x: a, y, w: ww, h: hh, s });
    }
  }

  function showTip(ev) {
    const tip = el('g-tip'), box = el('gantt').getBoundingClientRect();
    const mx = ev.clientX - box.left, my = ev.clientY - box.top;
    let hit = null;
    for (const r of rects)
      if (mx >= r.x && mx <= r.x + r.w && my >= r.y && my <= r.y + r.h) hit = r.s;
    if (!hit) { tip.hidden = true; return; }
    const p = data.patients[hit.patientId - 1];
    tip.innerHTML =
      `<b>Patient ${hit.patientId}</b>` + (priorityOn ? ` (priority ${hit.priority})` : '') +
      `<br>Doctor ${hit.server}` +
      `<br>Start ${hit.start.toFixed(3)} &rarr; End ${hit.end.toFixed(3)}` +
      `<br>Duration ${hit.duration.toFixed(3)} (total service ${p.service.toFixed(3)})` +
      (hit.interrupted ? '<br>Interrupted by an urgent patient' : '') +
      (hit.resumed ? '<br>Resumed segment' : '');
    tip.style.left = ev.clientX + 14 + 'px';
    tip.style.top = ev.clientY + 14 + 'px';
    tip.hidden = false;
  }

  function init() {
    el('g-win').addEventListener('input', draw);
    el('g-pos').addEventListener('input', draw);
    el('gantt').addEventListener('mousemove', showTip);
    el('gantt').addEventListener('mouseleave', () => { el('g-tip').hidden = true; });
    window.addEventListener('resize', draw);
  }

  return { init, setData, draw };
})();