// Form padhna, /api/simulate ko call karna, results dikhana.
const $ = id => document.getElementById(id);
const f = (x, d = 3) => (x === null || x === undefined) ? '—' : Number(x).toFixed(d);

// Distribution type ke hisaab se labels/fields badalna
function setupDist(prefix) {
  const update = () => {
    const kind = $(prefix + '-kind').value;
    const l1 = $(prefix + '-l1'), l2 = $(prefix + '-l2'), wrap = $(prefix + '-p2-wrap');
    wrap.hidden = kind !== 'uniform';
    l1.textContent = kind === 'exponential' ? 'Mean' : kind === 'uniform' ? 'Min' : 'Value';
    l2.textContent = 'Max';
  };
  $(prefix + '-kind').addEventListener('change', update);
  update();
}

function readRequest() {
  const n = id => Number($(id).value);
  return {
    servers: n('servers'),
    patients: n('patients'),
    arrival: { kind: $('a-kind').value, p1: n('a-p1'), p2: n('a-p2') },
    service: { kind: $('s-kind').value, p1: n('s-p1'), p2: n('s-p2') },
    priority: $('priority').value,
    urgentProbability: 0.3,
    priorityMin: n('pmin'),
    priorityMax: n('pmax'),
    priLcgA: n('pa'),
    priLcgB: n('pc'),
    priLcgM: n('pm'),
    prioritySeed: n('pseed'),
    seed: n('seed')
  };
}

function showError(msg) { const e = $('error'); e.textContent = msg; e.hidden = false; }

async function run() {
  $('error').hidden = true;
  $('run').disabled = true;
  try {
    const res = await fetch('/api/simulate', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(readRequest())
    });
    const data = await res.json();
    if (!res.ok) throw new Error(data.error || ('Server error ' + res.status));
    render(data);
  } catch (e) {
    showError(e.message);
  } finally {
    $('run').disabled = false;
  }
}

function render(d) {
  const m = d.metrics;
  $('results').hidden = false;
  $('model-label').textContent = d.model + ' · ' + d.discipline;
  $('model-label').hidden = false;

  const cards = [
    ['Average waiting time (WT)', f(m.avgWaiting)],
    ['Average turnaround time (TA)', f(m.avgTurnaround)],
    ['Server utilization', f(m.utilization * 100, 1) + ' %'],
    ['Time-average queue length (Lq)', f(m.avgQueueLength)],
    ['Average response time (RT)', f(m.avgResponse)],
    ['Total simulation time', f(m.totalTime, 2)]
  ];
  $('kpi').innerHTML = cards.map(([t, v]) => `<div><span>${t}</span><b>${v}</b></div>`).join('');

  // Per-priority table (sirf priority modes mein)
  $('priority-table').innerHTML = d.discipline.startsWith('Priority')
    ? '<table><tr><th>Priority</th><th>Patients</th><th>Avg waiting</th><th>Avg turnaround</th></tr>' +
      d.byPriority.map(p =>
        `<tr><td>${p.priority === 1 ? '1 (highest)' : p.priority}</td><td>${p.count}</td>` +
        `<td>${f(p.avgWaiting)}</td><td>${f(p.avgTurnaround)}</td></tr>`).join('') +
      '</table>'
    : '';

  renderTheory(d);
  // $('notes').innerHTML = d.notes.map(n => `<li>${n}</li>`).join('');
  Gantt.setData(d);
  Charts.render(d.graphs);
    Records.render(d);
}

function renderTheory(d) {
  const th = d.theory, m = d.metrics, box = $('theory');
  if (!th) {
    box.innerHTML = '<p class="hint">Not shown: the course PDF gives no analytical formulas for priority queues.</p>';
    return;
  }
  if (!th.isStable) {
    box.innerHTML = `<div class="warn">${th.message} (rho = ${f(th.rho)})</div>`;
    return;
  }
  const rows = [
    ['Utilization (rho)', th.rho, m.utilization],
    ['P0', th.p0, null],
    ['Lq', th.lq, m.avgQueueLength],
    ['L', th.l, null],
    ['Wq (vs average waiting)', th.wq, m.avgWaiting],
    ['W (vs average turnaround)', th.w, m.avgTurnaround],
    ['P(wait)', th.pWait, null]
  ];
  box.innerHTML =
    `<p class="hint">${th.model} &mdash; ${th.isExact ? 'exact formulas' : 'APPROXIMATION'} ` +
    `(lambda = ${f(th.lambda, 4)}, mu = ${f(th.mu, 4)})</p>` +
    '<table><tr><th>Measure</th><th>Theory</th><th>Simulation</th></tr>' +
    rows.map(r => `<tr><td>${r[0]}</td><td>${f(r[1])}</td><td>${f(r[2])}</td></tr>`).join('') +
    '</table>';
}

setupDist('a');
setupDist('s');
function syncPriority() {
  const on = $('priority').value !== 'none';
  document.querySelectorAll('.pri').forEach(e => { e.hidden = !on; });
}
$('priority').addEventListener('change', syncPriority);
syncPriority();
Gantt.init();
$('run').addEventListener('click', run);
Records.init();
Calc.init();
Nav.init();