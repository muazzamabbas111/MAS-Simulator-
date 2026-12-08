// 4 time-based graphs, Chart.js se. Har Run pe purane charts destroy karke naye banate hain.
const Charts = (() => {
  let charts = [];
  const css = n => getComputedStyle(document.documentElement).getPropertyValue(n).trim();

  function make(canvasId, title, yLabel, points, opts = {}) {
    const fg = css('--fg'), mut = css('--mut'), grid = css('--grid');
    return new Chart(document.getElementById(canvasId), {
      type: 'line',
      data: {
        datasets: [{
          label: title,
          data: points,                       // [{x, y}, ...]
          borderColor: opts.color || '#3b82f6',
          backgroundColor: opts.color || '#3b82f6',
          borderWidth: 1.6,
          pointRadius: 0,
          pointHitRadius: 6,
          stepped: opts.stepped ? 'after' : false,   // 'after': value agle point tak wahi rehti hai
          tension: 0
        }]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        animation: false,
        parsing: false,
        normalized: true,
        interaction: { mode: 'nearest', axis: 'x', intersect: false },
        plugins: {
          legend: { display: false },
          title: { display: true, text: title, color: fg },
          tooltip: {
            callbacks: {
              title: items => 'time = ' + items[0].parsed.x.toFixed(3),
              label: item => yLabel + ' = ' + item.parsed.y.toFixed(3)
            }
          }
        },
        scales: {
          x: {
            type: 'linear',
            title: { display: true, text: 'Simulation time', color: mut },
            ticks: { color: mut }, grid: { color: grid }
          },
          y: {
            beginAtZero: true,
            title: { display: true, text: yLabel, color: mut },
            ticks: { color: mut }, grid: { color: grid }
          }
        }
      }
    });
  }

  function render(g) {
    charts.forEach(c => c.destroy());
    charts = [];
    if (typeof Chart === 'undefined') {
      document.getElementById('charts-error').hidden = false;
      return;
    }
    document.getElementById('charts-error').hidden = true;
    charts = [
      make('ch-wait', 'Average waiting time vs simulation time', 'Average waiting time', g.avgWaitingVsTime, { color: '#e5484d' }),
      make('ch-arr', 'Cumulative patient arrivals vs simulation time', 'Patients arrived', g.cumulativeArrivals, { color: '#10b981', stepped: true }),
      make('ch-ta', 'Average turnaround time vs simulation time', 'Average turnaround time', g.avgTurnaroundVsTime, { color: '#8b5cf6' }),
      make('ch-q', 'Queue length vs simulation time', 'Patients waiting', g.queueLength, { color: '#3b82f6', stepped: true })
    ];
  }

  return { render };
})();