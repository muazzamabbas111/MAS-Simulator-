namespace MasSimulator.Analytics;

// Formulas PDF p.3-5 se. Time units consistent rakhna (lambda aur mu per minute).
public static class SingleServerModels
{
    // M/M/1 (PDF p.3-4), exact
    public static QueueMetrics MM1(double lambda, double mu)
    {
        Validate(lambda, mu);
        double rho = lambda / mu;
        if (rho >= 1) return Unstable("M/M/1", true, lambda, mu, rho);
        double lq = rho * rho / (1 - rho);
        return Build("M/M/1", true, lambda, mu, rho, 1 - rho, lq);
    }

    // M/G/1 (PDF p.4), exact. varS = service-time variance (sigma_s^2)
    public static QueueMetrics MG1(double lambda, double mu, double varS)
    {
        Validate(lambda, mu);
        if (varS < 0) throw new ArgumentException("Variance cannot be negative.");
        double rho = lambda / mu;
        if (rho >= 1) return Unstable("M/G/1", true, lambda, mu, rho);
        double lq = (lambda * lambda * varS + rho * rho) / (2 * (1 - rho));
        return Build("M/G/1", true, lambda, mu, rho, 1 - rho, lq);
    }

    // G/G/1 (PDF p.5), Marchal approximation
    public static QueueMetrics GG1(double lambda, double mu, double varA, double varS)
    {
        Validate(lambda, mu);
        if (varA < 0 || varS < 0) throw new ArgumentException("Variance cannot be negative.");
        double rho = lambda / mu;
        if (rho >= 1) return Unstable("G/G/1", false, lambda, mu, rho);
        double ca2 = varA / Math.Pow(1 / lambda, 2);   // Ca^2
        double cs2 = varS / Math.Pow(1 / mu, 2);       // Cs^2
        double lq = rho * rho * (1 + cs2) * (ca2 + rho * rho * cs2)
                    / (2 * (1 - rho) * (1 + rho * rho * cs2));
        // PDF G/G/1 ke liye P0 nahi deta (sirf "idle fraction = 1 - rho"), isliye null.
        return Build("G/G/1", false, lambda, mu, rho, null, lq);
    }

    // Common: Wq = Lq/lambda, W = Wq + 1/mu, L = lambda*W
    private static QueueMetrics Build(string model, bool exact, double lambda,
        double mu, double rho, double? p0, double lq)
    {
        double wq = lq / lambda;
        double w = wq + 1 / mu;
        double l = lambda * w;
        return new QueueMetrics(model, exact, true, null, lambda, mu, rho,
                                p0, lq, l, wq, w, null);
    }

    private static QueueMetrics Unstable(string model, bool exact, double lambda,
        double mu, double rho) =>
        new(model, exact, false, "Unstable: rho >= 1, steady-state formulas are not valid.",
            lambda, mu, rho, null, null, null, null, null, null);

    private static void Validate(double lambda, double mu)
    {
        if (lambda <= 0 || mu <= 0)
            throw new ArgumentException("lambda and mu must be positive.");
    }
}