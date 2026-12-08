// LCG demonstration aur single-variate calculator
const Rng = (() => {
  const $ = id => document.getElementById(id);
  const num = id => Number($(id).value);

  async function post(url, body) {
    const res = await fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' },
                                   body: JSON.stringify(body) });
    const d = await res.json();
    if (!res.ok) throw new Error(d.error || ('Server error ' + res.status));
    return d;
  }

  function parseObs(text) {
    const parts = text.split(/[\s,;]+/).filter(s => s.length);
    const v = parts.map(Number);
    if (v.some(x => Number.isNaN(x))) throw new Error('Observations mein sirf numbers hone chahiye.');
    return v;
  }

  // Kind ke hisaab se kaunse parameter fields dikhane hain
  function sync(p) {
    const k = $(p + '-kind').value;
    $(p + '-p1w').hidden = !(k === 'uniform' || k === 'exponential');
    $(p + '-p2w').hidden = k !== 'uniform';
    $(p + '-lbw').hidden = k !== 'empirical';
    $(p + '-obsw').hidden = k !== 'empirical';
    $(p + '-l1').textContent = k === 'uniform' ? 'Min (a)' : 'Mean';
  }

  const fmt = (x, d) => x === null || x === undefined ? '—' : Number(x).toFixed(d);

  async function generate() {
    $('r-error').hidden = true;
    try {
      const kind = $('r-kind').value;
      const d = await post('/api/rng', {
        seed: num('r-seed'), a: num('r-a'), b: num('r-b'), m: num('r-m'), count: num('r-count'),
        transform: kind, p1: num('r-p1'), p2: num('r-p2'),
        observations: kind === 'empirical' ? parseObs($('r-obs').value) : null,
        lowerBound: num('r-lb')
      });
      $('r-result').hidden = false;
      const stats = [['Mean of R', fmt(d.meanR, 4)], ['Variance of R', fmt(d.varianceR, 4)]];
      if (d.meanValue !== null) stats.push(['Mean of generated X', fmt(d.meanValue, 4)]);
      stats.push(['First repeat at', d.firstRepeatIndex === null ? 'none' : 'x' + d.firstRepeatIndex],
                 ['Cycle length', d.cycleLength === null ? '—' : d.cycleLength]);
      $('r-stats').innerHTML = stats.map(([t, v]) => `<div><span>${t}</span><b>${v}</b></div>`).join('');
      $('r-formula').textContent = 'Formula: ' + d.formula;
      $('r-notes').innerHTML = d.notes.map(n => `<li>${n}</li>`).join('');
      const hasX = kind !== 'none';
      $('r-table').innerHTML =
        '<tr><th>i</th><th>x<sub>i</sub></th><th>R<sub>i</sub> = x<sub>i</sub>/m</th>' + (hasX ? '<th>Variate</th>' : '') + '</tr>' +
        `<tr><td>0 (seed)</td><td>${num('r-seed')}</td><td>—</td>${hasX ? '<td>—</td>' : ''}</tr>` +
        d.rows.map(r => `<tr><td>${r.index}</td><td>${r.x}</td><td>${fmt(r.r, 6)}</td>` +
          (hasX ? `<td>${fmt(r.value, 4)}</td>` : '') + '</tr>').join('');
    } catch (e) {
      $('r-error').textContent = e.message; $('r-error').hidden = false;
    }
  }

  async function compute() {
    $('v-error').hidden = true; $('v-out').textContent = '';
    try {
      const kind = $('v-kind').value;
      const d = await post('/api/variate', {
        kind, p1: num('v-p1'), p2: num('v-p2'),
        observations: kind === 'empirical' ? parseObs($('v-obs').value) : null,
        lowerBound: num('v-lb'), r: num('v-r')
      });
      $('v-out').innerHTML = `<b>Value = ${Number(d.value).toFixed(4)}</b><br>Formula: ${d.formula}<br>Working: ${d.working}`;
    } catch (e) {
      $('v-error').textContent = e.message; $('v-error').hidden = false;
    }
  }

  function setVals(map) { for (const [id, v] of Object.entries(map)) $(id).value = v; }

  function init() {
    $('r-kind').addEventListener('change', () => sync('r'));
    $('v-kind').addEventListener('change', () => sync('v'));
    $('r-run').addEventListener('click', generate);
    $('v-run').addEventListener('click', compute);
    $('r-pdf').addEventListener('click', () => {
      setVals({ 'r-seed': 73, 'r-a': 5, 'r-b': 2, 'r-m': 123, 'r-count': 4, 'r-kind': 'none' });
      sync('r'); generate();
    });
    $('r-def').addEventListener('click', () => {
      setVals({ 'r-seed': 12345, 'r-a': 1664525, 'r-b': 1013904223, 'r-m': 4294967296,
                'r-count': 20, 'r-kind': 'none' });
      sync('r'); generate();
    });
    $('v-ex1').addEventListener('click', () => {
      setVals({ 'v-kind': 'uniform', 'v-p1': 10, 'v-p2': 15, 'v-r': 0.6733 }); sync('v'); compute();
    });
    $('v-ex2').addEventListener('click', () => {
      setVals({ 'v-kind': 'empirical', 'v-obs': '0.80 1.24 1.45 1.83 2.76', 'v-lb': 0.8, 'v-r': 0.71 });
      sync('v'); compute();
    });
    $('v-ex3').addEventListener('click', () => {
      setVals({ 'v-kind': 'exponential', 'v-p1': 15, 'v-r': 0.5 }); sync('v'); compute();
    });
    sync('r'); sync('v');
  }

  init();
  return { init };
})();