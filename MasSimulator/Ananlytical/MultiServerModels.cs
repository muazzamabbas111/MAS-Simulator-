namespace MasSimulator.Analytics;

// Formulas PDF p.5-6 se.
public static class MultiServerModels
{
    // M/M/c (PDF p.5), exact
    public static QueueMetrics MMc(double lambda, double mu, int c)
    {
        Validate(lambda, mu, c);
        double rho = lambda / (c * mu);
        string name = $"M/M/{c}";
        if (rho >= 1) return Unstable(name, true, lambda, mu, rho);
        var r = Reference(lambda, mu, c);
        return Build(name, true, lambda, mu, rho, r.P0, r.Lq, r.PWait);
    }

    // M/G/c (PDF p.6), approximation. PDF ke example mein Ca^2 = 1 liya gaya hai.
    public static QueueMetrics MGc(double lambda, double mu, int c, double varS)
    {
        Validate(lambda, mu, c);
        if (varS < 0) throw new ArgumentException("Variance cannot be negative.");
        double cs2 = varS / Math.Pow(1 / mu, 2);
        return Approx($"M/G/{c}", lambda, mu, c, 1.0, cs2);
    }

    // G/G/c (PDF p.6), approximation
    public static QueueMetrics GGc(double lambda, double mu, int c, double varA, double varS)
    {
        Validate(lambda, mu, c);
        if (varA < 0 || varS < 0) throw new ArgumentException("Variance cannot be negative.");
        double ca2 = varA / Math.Pow(1 / lambda, 2);
        double cs2 = varS / Math.Pow(1 / mu, 2);
        return Approx($"G/G/{c}", lambda, mu, c, ca2, cs2);
    }

    // Step 1: M/M/c reference. Step 2: Wq(G/G/c) ~ Wq(M/M/c) * (Ca^2 + Cs^2) / 2
    private static QueueMetrics Approx(string name, double lambda, double mu, int c,
        double ca2, double cs2)
    {
        double rho = lambda / (c * mu);
        if (rho >= 1) return Unstable(name, false, lambda, mu, rho);
        var r = Reference(lambda, mu, c);
        double wqRef = r.Lq / lambda;
        double wq = wqRef * (ca2 + cs2) / 2;
        double lq = lambda * wq;
        // PDF approximation ke liye P0 aur P(wait) nahi deta, isliye null.
        return Build(name, false, lambda, mu, rho, null, lq, null);
    }

    // PDF p.5: P0, Lq, P(wait). term = a^n/n!
    private static (double P0, double Lq, double PWait) Reference(double lambda, double mu, int c)
    {
        double a = lambda / mu;
        double rho = a / c;
        double sum = 0, term = 1;
        for (int n = 0; n < c; n++)
        {
            sum += term;          // a^n / n!
            term *= a / (n + 1);
        }
        // loop ke baad term = a^c / c!
        double last = term / (1 - rho);                       // a^c / (c!(1-rho))
        double p0 = 1 / (sum + last);
        double lq = p0 * term * rho / ((1 - rho) * (1 - rho));
        double pWait = p0 * last;
        return (p0, lq, pWait);
    }

    private static QueueMetrics Build(string name, bool exact, double lambda, double mu,
        double rho, double? p0, double lq, double? pWait)
    {
        double wq = lq / lambda;
        double w = wq + 1 / mu;
        double l = lambda * w;
        return new QueueMetrics(name, exact, true, null, lambda, mu, rho,
                                p0, lq, l, wq, w, pWait);
    }

    private static QueueMetrics Unstable(string name, bool exact, double lambda, double mu,
        double rho) =>
        new(name, exact, false, "Unstable: rho >= 1, steady-state formulas are not valid.",
            lambda, mu, rho, null, null, null, null, null, null);

    private static void Validate(double lambda, double mu, int c)
    {
        if (lambda <= 0 || mu <= 0) throw new ArgumentException("lambda and mu must be positive.");
        if (c < 1) throw new ArgumentException("c must be at least 1.");
    }
}