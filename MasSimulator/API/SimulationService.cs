using MasSimulator.Analytics;
using MasSimulator.Simulation;

namespace MasSimulator.Api;

public static class SimulationService
{
    public const int MaxPatients = 20000, MaxServers = 20;

    public static SimulationResponse Run(SimulationRequest req)
    {
        if (req == null) throw new ArgumentException("Request body is missing.");
        if (req.Patients < 1 || req.Patients > MaxPatients)
            throw new ArgumentException($"patients must be between 1 and {MaxPatients}.");
        if (req.Servers < 1 || req.Servers > MaxServers)
            throw new ArgumentException($"servers must be between 1 and {MaxServers}.");
        if (req.UrgentProbability < 0 || req.UrgentProbability > 1)
            throw new ArgumentException("urgentProbability must be between 0 and 1.");
        if (req.Seed < 0 || req.Seed > 1_000_000_000_000)
            throw new ArgumentException("seed must be between 0 and 1,000,000,000,000.");

        var arrival = ToSpec(req.Arrival, "arrival");
        var service = ToSpec(req.Service, "service");
        var mode = ParseMode(req.Priority);

        long a = req.LcgA ?? InputGenerator.DefaultA;
        long b = req.LcgB ?? InputGenerator.DefaultB;
        long m = req.LcgM ?? InputGenerator.DefaultM;
        if (a < 1 || b < 0 || m < 2) throw new ArgumentException("LCG needs a >= 1, b >= 0, m >= 2.");
        if ((double)a * (m - 1) + b >= (double)long.MaxValue)
            throw new ArgumentException("LCG parameters are too large (arithmetic overflow).");

        // Bina priority: sab patients priority 1. Arrivals/services dono tarah same seed pe same.
              List<(double Arrival, double Service, int Priority)> input;
        if (mode == PriorityMode.None)
            input = InputGenerator.Generate(req.Patients, arrival, service, req.Seed, a, b, m)
                .Select(x => (x.Arrival, x.Service, 1)).ToList();
        else if (req.PriorityMin.HasValue && req.PriorityMax.HasValue)
        {
            long pa = req.PriLcgA ?? 55, pb = req.PriLcgB ?? 9, pm = req.PriLcgM ?? 1994;
            long pSeed = req.PrioritySeed ?? 10112166;
            if (pa < 1 || pb < 0 || pm < 2 || pSeed < 0)
                throw new ArgumentException("Priority LCG needs a >= 1, c >= 0, m >= 2 and seed >= 0.");
            if ((double)pa * Math.Max(pSeed, pm - 1) + pb >= (double)long.MaxValue)
                throw new ArgumentException("Priority LCG parameters are too large (arithmetic overflow).");
            input = InputGenerator.GenerateWithPriorityRange(req.Patients, arrival, service, req.Seed,
                a, b, m, req.PriorityMin.Value, req.PriorityMax.Value, pa, pb, pm, pSeed);
        }
        else
            input = InputGenerator.GeneratePrioritized(req.Patients, arrival, service, req.Seed,
                req.UrgentProbability, a, b, m);

        var r = Simulator.Run(input, req.Servers, mode);
        var theory = Theory(mode, arrival, service, req.Servers);
        string model = ModelName(arrival, service, req.Servers);

        return new SimulationResponse(
            model, DisciplineName(mode),
            new MetricsDto(r.Patients.Count, req.Servers, r.TotalTime, r.AvgWaiting,
                r.AvgTurnaround, r.AvgResponse, r.AvgQueueLength, r.Utilization),
            r.Patients.GroupBy(p => p.Priority).OrderBy(g => g.Key)
                .Select(g => new PriorityStatDto(g.Key, g.Count(),
                    g.Average(p => p.Waiting), g.Average(p => p.Turnaround))).ToList(),
            theory,
            BuildGraphs(r),
            r.Segments.Select(s => new SegmentDto(s.Server, s.PatientId, s.Start, s.End,
                s.End - s.Start, s.Interrupted)).ToList(),
            r.Patients.Select(p => new PatientDto(p.Id, p.Priority, p.Interarrival, p.Arrival,
                p.Service, p.FirstStart!.Value, p.End!.Value, p.Server!.Value, p.Interruptions,
                p.Waiting, p.Turnaround, p.Response)).ToList(),
            r.Log.Select(l => new LogDto(l.Time, l.Type, l.PatientId, l.Server)).ToList(),
            BuildNotes(mode, theory, arrival, req.Servers));
    }

    private static GraphsDto BuildGraphs(SimulationResult r)
    {
        var byEnd = r.Patients.OrderBy(p => p.End).ThenBy(p => p.Id).ToList();
        var wait = new List<PointDto>();
        var ta = new List<PointDto>();
        double sw = 0, st = 0;
        for (int i = 0; i < byEnd.Count; i++)
        {
            sw += byEnd[i].Waiting;
            st += byEnd[i].Turnaround;
            wait.Add(new PointDto(byEnd[i].End!.Value, sw / (i + 1)));
            ta.Add(new PointDto(byEnd[i].End!.Value, st / (i + 1)));
        }
        var cum = r.Patients.Select((p, i) => new PointDto(p.Arrival, i + 1)).ToList();
        var queue = r.QueuePoints.Select(q => new PointDto(q.Time, q.Length)).ToList();
        return new GraphsDto(wait, cum, ta, queue);
    }

    // Sirf bina priority (PDF mein priority ke analytical formulas nahi hain).
    private static QueueMetrics? Theory(PriorityMode mode, DistributionSpec arr,
        DistributionSpec svc, int c)
    {
        if (mode != PriorityMode.None) return null;
        double lambda = 1 / arr.Mean, mu = 1 / svc.Mean;
        bool am = arr.Kind == DistKind.Exponential, sm = svc.Kind == DistKind.Exponential;
        if (c == 1)
            return am && sm ? SingleServerModels.MM1(lambda, mu)
                 : am ? SingleServerModels.MG1(lambda, mu, svc.Variance)
                 : SingleServerModels.GG1(lambda, mu, arr.Variance, svc.Variance);
        return am && sm ? MultiServerModels.MMc(lambda, mu, c)
             : am ? MultiServerModels.MGc(lambda, mu, c, svc.Variance)
             : MultiServerModels.GGc(lambda, mu, c, arr.Variance, svc.Variance);
    }

    private static List<string> BuildNotes(PriorityMode mode, QueueMetrics? theory,
        DistributionSpec arr, int c)
    {
        var n = new List<string>
        {
            "Simulation starts with an empty system; no warm-up removal (the course PDF gives no warm-up formula).",
            "Graph series are derived from the event history (the PDF does not define them)."
        };
        if (mode != PriorityMode.None)
            n.Add("Theory comparison is not shown: the PDF supplies no analytical priority-queue formulas.");
        if (theory != null && !theory.IsExact)
            n.Add("Theory values are approximations (PDF pp.5-6).");
        if (theory != null && !theory.IsStable)
            n.Add("System is unstable (rho >= 1): the queue grows without bound, simulated averages depend on run length.");
        if (c > 1 && arr.Kind != DistKind.Exponential)
            n.Add("PDF warns the G/G/c approximation may not work well when interarrival times are not exponential.");
        return n;
    }

    private static string ModelName(DistributionSpec a, DistributionSpec s, int c)
        => $"{(a.Kind == DistKind.Exponential ? "M" : "G")}/{(s.Kind == DistKind.Exponential ? "M" : "G")}/{c}";

    private static string DisciplineName(PriorityMode m) => m switch
    {
        PriorityMode.NonPreemptive => "Priority (non-preemptive)",
        PriorityMode.Preemptive => "Priority (preemptive-resume)",
        _ => "FCFS (no priority)"
    };

    private static PriorityMode ParseMode(string? s)
    {
        string k = (s ?? "none").Trim().ToLowerInvariant().Replace("-", "").Replace("_", "").Replace(" ", "");
        return k switch
        {
            "" or "none" => PriorityMode.None,
            "nonpreemptive" => PriorityMode.NonPreemptive,
            "preemptive" => PriorityMode.Preemptive,
            _ => throw new ArgumentException("priority must be none, nonpreemptive or preemptive.")
        };
    }

    private static DistributionSpec ToSpec(DistributionDto? d, string what)
    {
        if (d == null) throw new ArgumentException($"{what} distribution is missing.");
        var kind = (d.Kind ?? "").Trim().ToLowerInvariant() switch
        {
            "exponential" => DistKind.Exponential,
            "uniform" => DistKind.Uniform,
            "deterministic" => DistKind.Deterministic,
            _ => throw new ArgumentException($"{what}: unknown distribution kind '{d.Kind}'.")
        };
        var spec = new DistributionSpec(kind, d.P1, d.P2);
        try { spec.Validate(); }
        catch (ArgumentException) { throw new ArgumentException($"{what}: invalid parameters for {kind}."); }
        return spec;
    }
}