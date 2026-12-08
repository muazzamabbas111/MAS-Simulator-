// Analytical calculator: /api/analytical ko call karta hai (formulas server pe hain).
const Calc = (() => {
  const $ = id => document.getElementById(id);
  const f = x => (x === null || x === undefined) ? null : Number(x).toFixed(4);
    const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  // Har model ko kya inputs chahiye: c = servers, a = arrival variance, s = service variance
  const NEEDS = {
    mm1: { c: 0, a: 0, s: 0 }, mg1: { c: 0, a: 0, s: 1 }, gg1: { c: 0, a: 1, s: 1 },
    mmc: { c: 1, a: 0, s: 0 }, mgc: { c: 1, a: 0, s: 1 }, ggc: { c: 1, a: 1, s: 1 }
  };

  function sync() {
    const n = NEEDS[$('c-model').value];
    $('c-servers-wrap').hidden = !n.c;
    $('c-va-wrap').hidden = !n.a;
    $('c-vs-wrap').hidden = !n.s;
  }
  function syncMode() {
    const rate = $('c-mode').value === 'rate';
    $('c-l-a').textContent = rate ? 'Arrival rate λ' : 'Mean interarrival time E[A]';
    $('c-l-s').textContent = rate ? 'Service rate µ (per server)' : 'Mean service time E[S]';
  }
  async function calculate() {
    $('c-error').hidden = true;
    $('c-run').disabled = true;
    try {
      const n = id => Number($(id).value);
            let ea = n('c-ea'), es = n('c-es');
      if ($('c-mode').value === 'rate') {
        if (!(ea > 0)) throw new Error('Arrival rate λ must be greater than 0.');
        if (!(es > 0)) throw new Error('Service rate µ must be greater than 0.');
        ea = 1 / ea; es = 1 / es;      // E[A] = 1/λ, E[S] = 1/µ (PDF p.3)
      }
      const res = await fetch('/api/analytical', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          model: $('c-model').value,
                 meanInterarrival: ea,
          meanService: es,
          varianceInterarrival: n('c-va'),
          varianceService: n('c-vs'),
          servers: n('c-servers')
        })
      });
      const d = await res.json();
      if (!res.ok) throw new Error(d.error || ('Server error ' + res.status));
      show(d);
    } catch (e) {
      const box = $('c-error');
      box.textContent = e.message;
      box.hidden = false;
    } finally {
      $('c-run').disabled = false;
    }
  }

      function show(d) {
    const m = d.metrics;
    const multi = ['mmc', 'mgc', 'ggc'].includes($('c-model').value);
    $('c-result').hidden = false;
        $('c-working').innerHTML = (d.working || []).map(t => `<li>${esc(t)}</li>`).join('');
    // $('c-badge').textContent = m.model + ' · ' + (m.isExact ? 'Exact formulas' : 'Approximation');
    // $('c-badge').hidden = false;
    // $('c-source').textContent = 'Formulas: ' + d.source + (multi
      // ? ' · P0 = [ Σ(n=0 to c−1) aⁿ/n! + aᶜ / (c!(1 − ρ)) ]⁻¹, a = λ/µ, ρ = λ/(cµ)' : '');
    // $('c-notes').innerHTML = d.notes.map(t => `<li>${t}</li>`).join('');

    if (!m.isStable) {
      $('c-warn').innerHTML = `<div class="warn">${m.message} (rho = ${f(m.rho)})</div>`;
      $('c-table').innerHTML = row2([['Rho (ρ)', f(m.rho)]]);
      return;
    }
    $('c-warn').innerHTML = '';
    const rows = [
      ['Rho (ρ)', f(m.rho)],
      ['Lq', f(m.lq)],
      ['Wq', f(m.wq)],
      ['W', f(m.w)],
      ['L', f(m.l)],
      ['Idle (1 − ρ)', f(1 - m.rho)]
    ];
    if (multi) {
      const own = m.p0 !== null && m.p0 !== undefined;
      rows.push(['P0', own ? f(m.p0) : `${f(d.referenceP0)} (M/M/c reference value, PDF p.6)`]);
    }
    $('c-table').innerHTML = row2(rows);
  }
  const row2 = rows => '<table><tr><th>Measure</th><th>Value</th></tr>' +
    rows.map(r => `<tr><td>${r[0]}</td><td>${r[1]}</td></tr>`).join('') + '</table>';

  function init() {
    $('c-model').addEventListener('change', sync);
    $('c-run').addEventListener('click', calculate);
        $('c-mode').addEventListener('change', () => {
      // Dono taraf reciprocal hai (rate = 1/time), isliye values badalne par wahi masla bana rahta hai
      ['c-ea', 'c-es'].forEach(id => {
        const v = Number($(id).value);
        if (v > 0) $(id).value = Number((1 / v).toPrecision(10));
      });
      syncMode();
    });
    syncMode();
    sync();
  }

  return { init };
})();