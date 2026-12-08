namespace MasSimulator.Randomness;

// Har method R leta hai (0..1) aur ek variate wapas karta hai.
public static class Variates
{
    // PDF p.8: X = a + (b - a) R
    public static double Uniform(double a, double b, double r)
    {
        if (b < a) throw new ArgumentException("b must be >= a.");
        return a + (b - a) * r;
    }

    // PDF p.7: T = -mean * ln(R)
    public static double Exponential(double mean, double r)
    {
        if (mean <= 0) throw new ArgumentOutOfRangeException(nameof(mean));
        if (r <= 0 || r > 1) throw new ArgumentOutOfRangeException(nameof(r));
        return -mean * Math.Log(r);
    }

    // PDF p.8: interval i, slope a_i = (x_i - x_(i-1)) / (1/n),
    // X = x_(i-1) + a_i * (R - (i-1)/n)
    // sortedObs ascending hona chahiye.
    public static double Empirical(double[] sortedObs, double lowerBound, double r)
    {
        int n = sortedObs.Length;
        if (n == 0) throw new ArgumentException("No observations.");
        int i = (int)Math.Ceiling(r * n);        // R kis interval mein hai
        if (i < 1) i = 1;
        if (i > n) i = n;
        double xPrev = (i == 1) ? lowerBound : sortedObs[i - 2];
        double xi = sortedObs[i - 1];
        double slope = (xi - xPrev) / (1.0 / n);
        return xPrev + slope * (r - (double)(i - 1) / n);
    }
}