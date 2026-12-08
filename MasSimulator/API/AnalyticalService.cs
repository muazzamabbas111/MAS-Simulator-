using System.Globalization;
using MasSimulator.Analytics;

namespace MasSimulator.Api;

// Model: "mm1", "mg1", "gg1", "mmc", "mgc", "ggc" (slash ke saath bhi chalta hai: "M/M/c")
public record AnalyticalRequest(string Model, double MeanInterarrival, double MeanService,
    double VarianceInterarrival, double VarianceService, int Servers);

public record AnalyticalResponse(QueueMetrics Metrics, int Servers, double OfferedTraffic,
    double? Ca2, double? Cs2, string Source, List<string> Notes,
    double? ReferenceP0 = null, List<string>? Working = null);

public static class AnalyticalService
{
    public static AnalyticalResponse Calculate(AnalyticalRequest req)
    {
        if (req == null) throw new ArgumentException("Request body is missing.");
        string key = (req.Model ?? "").Trim().ToLowerInvariant().Replace("/", "");
        if (key is not ("mm1" or "mg1" or "gg1" or "mmc" or "mgc" or "ggc"))
            throw new ArgumentException("Unknown model. Choose M/M/1, M/G/1, G/G/1, M/M/c, M/G/c or G/G/c.");
        if (!(req.MeanInterarrival > 0)) throw new ArgumentException("Mean interarrival time must be greater than 0.");
        if (!(req.MeanService > 0)) throw new ArgumentException("Mean service time must be greater than 0.");

        bool multi = key is "mmc" or "mgc" or "ggc";
        bool needsVarA = key is "gg1" or "ggc";
        bool needsVarS = key is "mg1" or "gg1" or "mgc" or "ggc";
        int c = multi ? req.Servers : 1;     // single-server models mein servers ignore hote hain
        if (multi && (c < 1 || c > SimulationService.MaxServers))
            throw new ArgumentException($"Servers must be between 1 and {SimulationService.MaxServers}.");
        if (needsVarA && !(req.VarianceInterarrival >= 0))
            throw new ArgumentException("Variance of interarrival times cannot be negative.");
        if (needsVarS && !(req.VarianceService >= 0))
            throw new ArgumentException("Variance of service times cannot be negative.");

        double lambda = 1 / req.MeanInterarrival;     // lambda = 1 / E[A]   (PDF p.3)
        double mu = 1 / req.MeanService;              // mu = 1 / E[S]       (PDF p.3)
        double CsOf(double v) => v / Math.Pow(1 / mu, 2);
        double CaOf(double v) => v / Math.Pow(1 / lambda, 2);

        QueueMetrics m;
        double? ca2 = 1, cs2 = 1;                     // exponential ke liye C^2 = 1
        string source;
        switch (key)
        {
            case "mm1":
                m = SingleServerModels.MM1(lambda, mu); source = "PDF pp.3-4 (Section 3)"; break;
            case "mg1":
                m = SingleServerModels.MG1(lambda, mu, req.VarianceService);
                cs2 = CsOf(req.VarianceService); source = "PDF p.4 (Section 4)"; break;
            case "gg1":
                m = SingleServerModels.GG1(lambda, mu, req.VarianceInterarrival, req.VarianceService);
                ca2 = CaOf(req.VarianceInterarrival); cs2 = CsOf(req.VarianceService);
                source = "PDF p.5 (Section 5)"; break;
            case "mmc":
                m = MultiServerModels.MMc(lambda, mu, c); source = "PDF p.5 (Section 6)"; break;
            case "mgc":
                m = MultiServerModels.MGc(lambda, mu, c, req.VarianceService);
                cs2 = CsOf(req.VarianceService); source = "PDF p.6 (Section 7)"; break;
            default: // ggc
                m = MultiServerModels.GGc(lambda, mu, c, req.VarianceInterarrival, req.VarianceService);
                ca2 = CaOf(req.VarianceInterarrival); cs2 = CsOf(req.VarianceService);
                source = "PDF p.6 (Section 7)"; break;
        }

        var notes = new List<string> { "Use the same time unit for every input (lambda and mu are per that unit)." };
        notes.Add(m.IsExact
            ? "Exact steady-state formulas from the course PDF."
            : "APPROXIMATION from the course PDF; it is not an exact result.");
        if (key == "gg1")
            notes.Add("For G/G/1 the PDF gives the idle fraction = 1 - rho (shown as Idle).");
        if (key is "mgc" or "ggc")
            notes.Add("The P0 shown is the M/M/c reference value from the first step (PDF p.6); the PDF gives no P0 of its own for this approximation.");
        if (key == "mgc")
            notes.Add("M/G/c uses Ca^2 = 1 (exponential interarrival), as in the PDF's solved example.");
        if (key == "ggc")
            notes.Add("PDF warns this approximation may not work well when interarrival times are not exponential.");
        if (!m.IsStable)
            notes.Add("Unstable system: steady-state formulas are not valid, so no performance values are shown.");

        double? refP0 = (key is "mgc" or "ggc") && m.IsStable
            ? MultiServerModels.MMc(lambda, mu, c).P0
            : null;
        var working = BuildWorking(key, c, req.MeanInterarrival, req.MeanService,
            req.VarianceInterarrival, req.VarianceService, lambda, mu, m, ca2, cs2);
        return new AnalyticalResponse(m, c, lambda / mu, ca2, cs2, source, notes, refP0, working);
    }

    private static string N(double x) => x.ToString("0.######", CultureInfo.InvariantCulture);

    // Step-by-step working. Formulas: PDF pp.3-6. Final values come from the tested QueueMetrics.
    private static List<string> BuildWorking(string key, int c, double meanA, double meanS,
        double varA, double varS, double lambda, double mu, QueueMetrics m, double? ca2, double? cs2)
    {
        var w = new List<string>();
        bool multi = key is "mmc" or "mgc" or "ggc";
        bool approxMulti = key is "mgc" or "ggc";
        double rho = m.Rho;

        w.Add($"λ = 1/E[A] = 1/{N(meanA)} = {N(lambda)}");
        w.Add($"µ = 1/E[S] = 1/{N(meanS)} = {N(mu)}");
        w.Add(multi
            ? $"ρ = λ/(cµ) = {N(lambda)}/({c} × {N(mu)}) = {N(rho)}"
            : $"ρ = λ/µ = {N(lambda)}/{N(mu)} = {N(rho)}");
        if (!m.IsStable)
        {
            w.Add("ρ is not less than 1, so the steady-state formulas are not valid and nothing more is calculated.");
            return w;
        }

        double c2a = ca2 ?? 1, c2s = cs2 ?? 1;
        if (key is "gg1" or "ggc")
            w.Add($"Ca² = σa²/(1/λ)² = {N(varA)}/(1/{N(lambda)})² = {N(c2a)}");
        if (key == "mgc")
            w.Add("Ca² = 1 for M/G/c (exponential interarrival times, PDF p.6)");
        if (key == "mg1")
            w.Add($"σs² = {N(varS)}");
        if (key is "gg1" or "mgc" or "ggc")
            w.Add($"Cs² = σs²/(1/µ)² = {N(varS)}/(1/{N(mu)})² = {N(c2s)}");

        if (key == "mm1")
            w.Add($"Lq = ρ²/(1 − ρ) = {N(rho)}²/(1 − {N(rho)}) = {N(m.Lq!.Value)}");
        else if (key == "mg1")
            w.Add($"Lq = (λ²σs² + ρ²)/(2(1 − ρ)) = ({N(lambda)}² × {N(varS)} + {N(rho)}²)/(2 × (1 − {N(rho)})) = {N(m.Lq!.Value)}");
        else if (key == "gg1")
        {
            double num = rho * rho * (1 + c2s) * (c2a + rho * rho * c2s);
            double den = 2 * (1 - rho) * (1 + rho * rho * c2s);
            w.Add($"Marchal: Lq ≈ ρ²(1 + Cs²)(Ca² + ρ²Cs²) / (2(1 − ρ)(1 + ρ²Cs²)) = {N(num)} / {N(den)} = {N(m.Lq!.Value)}");
        }
        else
        {
            double a = lambda / mu;
            w.Add($"a = λ/µ = {N(lambda)}/{N(mu)} = {N(a)}");
            double sum = 0, term = 1;
            var terms = new List<string>();
            for (int n = 0; n < c; n++) { sum += term; terms.Add(N(term)); term *= a / (n + 1); }
            double last = term / (1 - rho);               // term is now a^c / c!
            var refM = MultiServerModels.MMc(lambda, mu, c);
            string sumText = c <= 6 ? string.Join(" + ", terms) + " = " + N(sum) : N(sum);
            w.Add($"Σ(n=0 to {c - 1}) aⁿ/n! = {sumText}");
            w.Add($"aᶜ/(c!(1 − ρ)) = {N(a)}^{c}/({c}! × (1 − {N(rho)})) = {N(last)}");
            w.Add($"P0 = [ {N(sum)} + {N(last)} ]⁻¹ = {N(refM.P0!.Value)}");
            if (key == "mmc")
                w.Add($"Lq = P0·aᶜ·ρ/(c!(1 − ρ)²) = {N(refM.P0!.Value)} × {N(a)}^{c} × {N(rho)} / ({c}! × (1 − {N(rho)})²) = {N(m.Lq!.Value)}");
            else
            {
                w.Add($"Lq(M/M/{c}) = P0·aᶜ·ρ/(c!(1 − ρ)²) = {N(refM.Lq!.Value)}");
                w.Add($"Wq(M/M/{c}) = Lq/λ = {N(refM.Lq!.Value)}/{N(lambda)} = {N(refM.Wq!.Value)}");
                w.Add($"Wq ≈ Wq(M/M/{c}) × (Ca² + Cs²)/2 = {N(refM.Wq!.Value)} × ({N(c2a)} + {N(c2s)})/2 = {N(m.Wq!.Value)}");
                w.Add($"Lq = λ·Wq = {N(lambda)} × {N(m.Wq!.Value)} = {N(m.Lq!.Value)}");
            }
        }

        if (!approxMulti)
            w.Add($"Wq = Lq/λ = {N(m.Lq!.Value)}/{N(lambda)} = {N(m.Wq!.Value)}");
        w.Add($"W = Wq + 1/µ = {N(m.Wq!.Value)} + 1/{N(mu)} = {N(m.W!.Value)}");
        w.Add($"L = λW = {N(lambda)} × {N(m.W!.Value)} = {N(m.L!.Value)}");
        w.Add($"Idle = 1 − ρ = 1 − {N(rho)} = {N(1 - rho)}");
        return w;
    }
}