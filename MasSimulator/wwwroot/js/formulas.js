// Formula reference: data yahin hai. Status: exact / approx / def / gap / ext
const Formulas = (() => {
  const LABEL = { exact: 'Exact', approx: 'Approximation', def: 'Definition',
                  gap: 'Not supplied in PDF', ext: 'External extension' };
  // Har row: [name, formula, PDF page, status, in app?]
  const DATA = [
    ['Symbols (Section 1)', [
      ['Rates', 'λ = 1 / E[A],   µ = 1 / E[S]', '3', 'def', 'Yes'],
      ['Variability', 'Ca² = σa² / (1/λ)²,   Cs² = σs² / (1/µ)²', '5', 'def', 'Yes']]],
    ['M/M/1 (steady state, needs ρ < 1)', [
      ['Utilization, P0', 'ρ = λ/µ,   P0 = 1 − ρ', '3', 'exact', 'Yes'],
      ['Queue length', 'Lq = ρ² / (1 − ρ)', '4', 'exact', 'Yes'],
      ['Times and L', 'Wq = Lq/λ,   W = Wq + 1/µ,   L = λW = ρ/(1 − ρ)', '4', 'exact', 'Yes'],
      ['State probability', 'Pn = (1 − ρ) ρⁿ', '4', 'exact', 'No']]],
    ['M/G/1', [
      ['Queue length', 'Lq = (λ²σs² + ρ²) / (2(1 − ρ))   (check the printed formula on p.4)', '4', 'exact', 'Yes'],
      ['Other measures', 'Wq = Lq/λ,   W = Wq + 1/µ,   L = λW,   P0 = 1 − ρ', '4', 'exact', 'Yes'],
      ['Pollaczek–Khinchine form', 'L = ρ + ρ²(1 + Cb²) / (2(1 − ρ)),   Cb = service SD / mean service time', '4', 'exact', 'No'],
      ['Uniform(a, b) service', 'E[S] = (a + b)/2,   σs² = (b − a)² / 12', '4', 'def', 'Yes']]],
    ['G/G/1', [
      ['Marchal approximation', 'Lq ≈ ρ²(1 + Cs²)(Ca² + ρ²Cs²) / (2(1 − ρ)(1 + ρ²Cs²))', '5', 'approx', 'Yes'],
      ['Other measures', 'Wq = Lq/λ,   W = Wq + 1/µ,   L = λW,   idle fraction = 1 − ρ', '5', 'approx', 'Yes']]],
    ['M/M/c (common queue, needs ρ < 1)', [
      ['Traffic', 'ρ = λ/(cµ),   a = λ/µ', '5', 'exact', 'Yes'],
      ['P0', 'P0 = [ Σ(n=0..c−1) aⁿ/n!  +  aᶜ / (c!(1 − ρ)) ]⁻¹', '5', 'exact', 'Yes'],
      ['Queue length', 'Lq = P0 · aᶜ · ρ / (c!(1 − ρ)²)', '5', 'exact', 'Yes'],
      ['Times and L', 'Wq = Lq/λ,   W = Wq + 1/µ,   L = λW', '5', 'exact', 'Yes'],
      ['Probability of waiting', 'P(wait) = P0 · aᶜ / (c!(1 − ρ))', '5', 'exact', 'Yes']]],
    ['M/G/c and G/G/c (approximations)', [
      ['Reference', 'Wq(M/M/c) = Lq(M/M/c) / λ', '6', 'approx', 'Yes'],
      ['Correction', 'Wq(G/G/c) ≈ Wq(M/M/c) · (Ca² + Cs²) / 2', '6', 'approx', 'Yes'],
      ['Other measures', 'Lq = λ·Wq,   W = Wq + 1/µ,   L = λW.   M/G/c uses Ca² = 1', '6', 'approx', 'Yes'],
      ['Error check', '% error = |Approximation − Reference| / Reference × 100%', '6', 'def', 'No'],
      ['Caution in PDF', 'Approximation may not work well when interarrival times are not exponential', '6', 'def', 'Yes (shown as a note)']]],
    ['Simulation measures and priority rules', [
      ['Per-patient measures', 'IAi = Ai − Ai−1,   TAi = Endi − Ai,   WTi = TAi − Si,   RTi = STi − Ai', '6', 'def', 'Yes'],
      ['Averages', 'Average TA = ΣTAi / n,   Average WT = ΣWTi / n,   Average RT = ΣRTi / n', '6', 'def', 'Yes'],
      ['Rules in handout', 'Smaller priority number = higher priority; equal priorities FIFO; number of Gantt charts = number of servers; server 1 preferred if free', '6–7', 'def', 'Yes'],
      ['Analytical priority formulas', 'No closed-form waiting/response/queue-length equation is given', '7', 'gap', 'No']]],
    ['Manual discrete-event simulation', [
      ['Example generators', 'p = −15 ln R (exponential, mean 15);   q = 10 + 5R (uniform)', '7', 'def', 'Yes'],
      ['Event times', 'Tnext arrival = Tcurrent + p,   Tdeparture = Tservice start + q,   Wi = STi − Ai', '7', 'def', 'Yes'],
      ['Time-weighted', 'Q = area under queue-length curve / T;   Utilization = area under busy-state curve / T', '7', 'def', 'Yes'],
      ['Observation-based', 'Wq = ΣWi / n', '7', 'def', 'Yes']]],
    ['Random numbers and variates', [
      ['LCG', 'xi = (a·xi−1 + b) mod m', '7–8', 'exact', 'Yes'],
      ['LCG example', 'm = 123, a = 5, b = 2, x0 = 73  →  121, 115, 85, 58', '8', 'def', 'Yes (unit test)'],
      ['Uniform variate', 'X = a + (b − a)R', '8', 'exact', 'Yes'],
      ['Empirical intervals', 'Pi = 1/n,   Fi = i/n,   ai = (xi − xi−1) / (1/n)', '8', 'exact', 'Yes'],
      ['Empirical inverse transform', 'X = F⁻¹(R) = xi−1 + ai (R − (i−1)/n)', '8', 'exact', 'Yes'],
      ['Exponential variate', 'T = −mean × ln(R)', '7', 'exact', 'Yes'],
      ['Exponential density', 'f(t) = λe^(−λt),  t > 0,   E[t] = 1/λ', '9', 'def', 'No'],
      ['Poisson counts', 'Pn(t) = (λt)ⁿ e^(−λt) / n!', '8–9', 'def', 'No']]],
    ['Goodness-of-fit tests and cost model', [
      ['Chi-square', 'pi = F(Ui) − F(Li),   Ei = n·pi,   χ² = Σ (Oi − Ei)² / Ei,   df = k − p − 1', '9', 'exact', 'No (planned)'],
      ['Kolmogorov–Smirnov', 'Dmax = max |Fn(x) − F0(x)|;   workbook rule Dcritical = 1.35/√N (shown only for its N = 100 example, not a general table)', '9–10', 'exact', 'No (planned)'],
      ['Queueing cost model', 'ETC(x) = EOC(x) + EWC(x),   EOC = C1·x,   EWC = C2·Ls', '10', 'exact', 'No (planned)']]],
    ['Not supplied in the PDF (pp.10–11)', [
      ['Distributions', 'Gamma, Normal, Weibull formulas', '8–9', 'gap', 'No'],
      ['Poisson generation', 'Acceptance-rejection algorithm / formula', '11', 'gap', 'No'],
      ['Chi-square bins', 'Range and class-width formulas', '9', 'gap', 'No'],
      ['KS table', 'Critical values for other N and significance levels', '10', 'gap', 'No'],
      ['Other models', 'Aspiration-level decision model; M/D/1 formulas', '10–11', 'gap', 'No'],
      ['Output analysis', 'Confidence intervals, replications, warm-up length, paired t-test, ANOVA', '10–11', 'gap', 'No']]],
    ['Added by this project (not from the PDF)', [
      ['Default LCG', 'a = 1664525, b = 1013904223, m = 2³² (the PDF example with m = 123 is too short for simulation)', '—', 'ext', 'Yes'],
      ['Multi-server utilization', 'busy-server area / (c · T)', '—', 'ext', 'Yes'],
      ['Empirical lower bound', 'x0 for the first interval (PDF does not give it)', '—', 'ext', 'Yes'],
      ['Preemption victim rule', 'Interrupt the running patient with the largest priority number; ties: highest server number', '—', 'ext', 'Yes'],
      ['Tie-break at equal time', 'Departure is processed before arrival', '—', 'ext', 'Yes'],
      ['Graph series', 'Running averages of WT and TA at each departure; cumulative arrivals; queue length steps', '—', 'ext', 'Yes'],
      ['Priority classes', '1 = urgent (configurable probability), 2 = normal', '—', 'ext', 'Yes']]]
  ];

  const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

  function render() {
    const q = document.getElementById('f-search').value.trim().toLowerCase();
    let html = '';
    for (const [title, rows] of DATA) {
      const shown = rows.filter(r => !q || (title + ' ' + r.join(' ')).toLowerCase().includes(q));
      if (!shown.length) continue;
      html += `<h3 class="sec-title">${esc(title)}</h3>` +
        '<div class="scroll"><table class="ftable"><tr><th>Topic</th><th>Formula</th><th>PDF page</th><th>Status</th><th>In app</th></tr>' +
        shown.map(r => `<tr><td>${esc(r[0])}</td><td class="f">${esc(r[1])}</td><td>${esc(r[2])}</td>` +
          `<td><span class="tag ${r[3]}">${LABEL[r[3]]}</span></td><td>${esc(r[4])}</td></tr>`).join('') +
        '</table></div>';
    }
    document.getElementById('f-body').innerHTML = html || '<p class="hint">Koi formula nahi mila.</p>';
  }

  document.getElementById('f-search').addEventListener('input', render);
  render();
  return { render };
})();