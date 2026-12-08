namespace MasSimulator.Randomness;

// Linear Congruential Generator (PDF p.7-8): x_i = (a * x_(i-1) + b) mod m
public class Lcg
{
    private readonly long _a, _b, _m;
    private long _x;                      // current value, starts at seed x0

    public Lcg(long seed, long a, long b, long m)
    {
        if (m <= 0) throw new ArgumentException("m must be positive.");
        _a = a; _b = b; _m = m; _x = seed;
    }

    // Next integer in the sequence
    public long NextInt()
    {
        _x = (_a * _x + _b) % _m;
        return _x;
    }

    // Random number R = x / m, so R lies between 0 and 1
    public double NextR() => (double)NextInt() / _m;
        // R > 0 chahiye kyunke ln(0) defined nahi hai (exponential formula mein)
    public double NextRPositive()
    {
        for (long i = 0; i < _m; i++)
        {
            double r = NextR();
            if (r > 0.0) return r;
        }
        throw new InvalidOperationException("LCG keeps producing 0; check a, b, m.");
    }
}