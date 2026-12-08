// Patient Records: last run ka customer-wise table, 100 rows per page.
const Records = (() => {
  const PAGE = 100;
  let data = null, page = 0;
  const $ = id => document.getElementById(id);
  const f = x => Number(x).toFixed(3);

  function render(d) {
    data = d; page = 0;
    $('rec-empty').hidden = true;
    $('rec-body').hidden = false;
    draw();
  }

  function draw() {
    const pri = data.discipline.startsWith('Priority');
    const rows = data.patients;
    const pages = Math.ceil(rows.length / PAGE);
    const slice = rows.slice(page * PAGE, (page + 1) * PAGE);

    $('rec-info').textContent =
      `${data.model} · ${data.discipline} · patients ${page * PAGE + 1}–${page * PAGE + slice.length} of ${rows.length}`;
    $('rec-prev').disabled = page === 0;
    $('rec-next').disabled = page >= pages - 1;

    let h = '<tr><th>Patient</th>' + (pri ? '<th>Priority</th>' : '') +
      '<th>Interarrival</th><th>Arrival</th><th>Service</th><th>First start</th><th>End</th>' +
      '<th>Final doctor</th>' + (pri ? '<th>Interruptions</th>' : '') +
      '<th>Waiting</th><th>Turnaround</th><th>Response</th></tr>';
    for (const p of slice) {
      h += `<tr><td>${p.id}</td>` + (pri ? `<td>${p.priority}</td>` : '') +
        `<td>${f(p.interarrival)}</td><td>${f(p.arrival)}</td><td>${f(p.service)}</td>` +
        `<td>${f(p.firstStart)}</td><td>${f(p.end)}</td><td>${p.server}</td>` +
        (pri ? `<td>${p.interruptions}</td>` : '') +
        `<td>${f(p.waiting)}</td><td>${f(p.turnaround)}</td><td>${f(p.response)}</td></tr>`;
    }
    $('rec-table').innerHTML = h;
  }

  function init() {
    $('rec-prev').addEventListener('click', () => { if (page > 0) { page--; draw(); } });
    $('rec-next').addEventListener('click', () => { page++; draw(); });
  }

  return { init, render };
})();