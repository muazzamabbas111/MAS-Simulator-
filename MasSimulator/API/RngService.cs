using System.Globalization;
using MasSimulator.Randomness;

namespace MasSimulator.Api;

// Transform: "none", "uniform", "exponential", "empirical"
public record RngRequest(long Seed, long A, long B, long M, int Count, string? Transform,
    double P1, double P2, double[]? Observations, double LowerBound);

public record RngRow(int Index, long X, double R, double? Value);

public record RngResponse(List<RngRow> Rows, double MeanR, double VarianceR, double? MeanValue,
    int? FirstRepeatIndex, int? CycleLength, string Formula, List<string> Notes);

// Kind: "uniform", "exponential", "empirical"
public record VariateRequest(string Kind, double P1, double P2, double[]? Observations,
    double LowerBound, double R);

public record VariateResponse(double Value, string Formula, string Working);

public static class RngService
{
    public const int MaxCount = 5000, MaxObservations = 1000;

    // LCG sequence: x_i = (a x_(i-1) + b) mod m, R_i = x_i / m (PDF pp.7-8)
    public static RngResponse Sequence(RngRequest req)
    {
        if (req == null) throw new ArgumentException("Request body is missing.");
        if (req.A < 1 || req.B < 0 || req.M < 2)
            throw new ArgumentException("LCG needs a >= 1, b >= 0 and m >= 2.");
        if (req.Seed < 0 || req.Seed >= req.M)
            throw new ArgumentException("Seed x0 must satisfy 0 <= x0 < m.");
        if ((double)req.A * (req.M - 1) + req.B >= (double)long.MaxValue)
            throw new ArgumentException("LCG parameters are too large (arithmetic overflow).");
        if (req.Count < 1 || req.Count > MaxCount)
            throw new ArgumentException($"Count must be between 1 and {MaxCount}.");

        string kind = NormalizeKind(req.Transform ?? "none", allowNone: true);
        var (transform, formula) = MakeTransform(kind, req.P1, req.P2, req.Observations, req.LowerBound);

        var g = new Lcg(req.Seed, req.A, req.B, req.M);
        var rows = new List<RngRow>(req.Count);
        var seen = new Dictionary<long, int> { [req.Seed] = 0 };
        int? repeatAt = null, cycle = null;
        double sumR = 0, sumR2 = 0, sumV = 0;
        int nV = 0;

        for (int i = 1; i <= req.Count; i++)
        {
            long x = g.NextInt();
            double r = (double)x / req.M;
            double? v = transform(r);
            rows.Add(new RngRow(i, x, r, v));
            sumR += r; sumR2 += r * r;
            if (v.HasValue) { sumV += v.Value; nV++; }
            if (repeatAt == null)
            {
                if (seen.TryGetValue(x, out int j)) { repeatAt = i; cycle = i - j; }
                else seen[x] = i;
            }
        }

        double meanR = sumR / req.Count;
        double varR = Math.Max(0, sumR2 / req.Count - meanR * meanR);

        var notes = new List<string>
        {
            "R = x / m, so R lies in [0, 1). For U(0,1) the expected mean is 0.5 and variance 1/12 = 0.0833."
        };
        notes.Add(repeatAt.HasValue
            ? $"The sequence repeats: x{repeatAt} equals an earlier value, so the cycle length is {cycle}."
            : "No value repeated within the generated numbers (the cycle is longer than the count).");
        if (kind == "exponential" && rows.Any(x => x.R <= 0))
            notes.Add("Rows with R = 0 are skipped for the exponential formula because ln(0) is undefined.");
        if (kind == "empirical")
            notes.Add("The PDF does not give x0 for the first interval; the lower bound you entered is our extension.");

        return new RngResponse(rows, meanR, varR, nV > 0 ? sumV / nV : null,
            repeatAt, cycle, formula, notes);
    }

    // Ek R se ek variate, steps ke saath
    public static VariateResponse Variate(VariateRequest req)
    {
        if (req == null) throw new ArgumentException("Request body is missing.");
        if (!(req.R >= 0 && req.R <= 1)) throw new ArgumentException("R must be between 0 and 1.");
        string kind = NormalizeKind(req.Kind ?? "", allowNone: false);
        var inv = CultureInfo.InvariantCulture;
        string N(double d) => d.ToString("0.######", inv);

        switch (kind)
        {
            case "uniform":
            {
                if (!(req.P2 >= req.P1)) throw new ArgumentException("Uniform needs max >= min.");
                double x = Variates.Uniform(req.P1, req.P2, req.R);
                return new VariateResponse(x, "X = a + (b - a)R (PDF p.8)",
                    $"X = {N(req.P1)} + ({N(req.P2)} - {N(req.P1)}) x {N(req.R)} = {N(x)}");
            }
            case "exponential":
            {
                if (!(req.P1 > 0)) throw new ArgumentException("Exponential mean must be greater than 0.");
                if (!(req.R > 0)) throw new ArgumentException("For the exponential formula R must be greater than 0 (ln 0 is undefined).");
                double x = Variates.Exponential(req.P1, req.R);
                return new VariateResponse(x, "T = -mean x ln(R) (PDF p.7)",
                    $"T = -{N(req.P1)} x ln({N(req.R)}) = {N(x)}");
            }
            default: // empirical
            {
                var sorted = PrepareObservations(req.Observations, req.LowerBound);
                int n = sorted.Length;
                int i = Math.Min(n, Math.Max(1, (int)Math.Ceiling(req.R * n)));
                double xPrev = i == 1 ? req.LowerBound : sorted[i - 2];
                double slope = (sorted[i - 1] - xPrev) / (1.0 / n);
                double x = Variates.Empirical(sorted, req.LowerBound, req.R);
                return new VariateResponse(x,
                    "X = x(i-1) + a_i (R - (i-1)/n), a_i = (x_i - x(i-1)) / (1/n) (PDF p.8)",
                    $"n = {n}, interval i = {i}, x(i-1) = {N(xPrev)}, a_i = {N(slope)}; " +
                    $"X = {N(xPrev)} + {N(slope)} x ({N(req.R)} - {i - 1}/{n}) = {N(x)}");
            }
        }
    }

    private static (Func<double, double?> F, string Formula) MakeTransform(
        string kind, double p1, double p2, double[]? obs, double lb)
    {
        switch (kind)
        {
            case "none":
                return (_ => null, "R = x / m");
            case "uniform":
                if (!(p2 >= p1)) throw new ArgumentException("Uniform needs max >= min.");
                return (r => Variates.Uniform(p1, p2, r), "X = a + (b - a)R (PDF p.8)");
            case "exponential":
                if (!(p1 > 0)) throw new ArgumentException("Exponential mean must be greater than 0.");
                return (r => r > 0 ? (double?)Variates.Exponential(p1, r) : null,
                        "T = -mean x ln(R) (PDF p.7)");
            default:
                var sorted = PrepareObservations(obs, lb);
                return (r => Variates.Empirical(sorted, lb, r),
                        "X = x(i-1) + a_i (R - (i-1)/n) (PDF p.8)");
        }
    }

    private static double[] PrepareObservations(double[]? obs, double lowerBound)
    {
        if (obs == null || obs.Length == 0)
            throw new ArgumentException("Empirical distribution needs at least one observation.");
        if (obs.Length > MaxObservations)
            throw new ArgumentException($"At most {MaxObservations} observations are allowed.");
        if (obs.Any(v => !double.IsFinite(v)) || !double.IsFinite(lowerBound))
            throw new ArgumentException("Observations and lower bound must be valid numbers.");
        var sorted = obs.OrderBy(v => v).ToArray();
        if (lowerBound > sorted[0])
            throw new ArgumentException("Lower bound x0 must not exceed the smallest observation.");
        return sorted;
    }

    private static string NormalizeKind(string s, bool allowNone)
    {
        string k = s.Trim().ToLowerInvariant();
        if (k is "uniform" or "exponential" or "empirical") return k;
        if (allowNone && k is "none" or "") return "none";
        throw new ArgumentException("Unknown distribution. Choose uniform, exponential or empirical" +
                                    (allowNone ? " (or none)." : "."));
    }
}