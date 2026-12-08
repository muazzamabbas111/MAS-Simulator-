using MasSimulator.Randomness;

namespace MasSimulator.Simulation;

public static class InputGenerator
{
    // External extension: PDF ka m=123 example simulation ke liye bahut chhota hai.
    public const long DefaultA = 1664525, DefaultB = 1013904223, DefaultM = 4294967296;

    // n patients ke (arrival time, service time) banata hai.
    public static List<(double Arrival, double Service)> Generate(
        int n, DistributionSpec arrival, DistributionSpec service, long seed,
        long a = DefaultA, long b = DefaultB, long m = DefaultM)
    {
        if (n < 1) throw new ArgumentException("n must be at least 1.");
        arrival.Validate();
        service.Validate();

        var arrivalGen = new Lcg(seed, a, b, m);
        var serviceGen = new Lcg((seed + 1_000_003) % m, a, b, m);   // alag stream

        var list = new List<(double, double)>(n);
        double t = 0;
        for (int i = 0; i < n; i++)
        {
            t += arrival.Sample(arrivalGen);          // T_next = T_current + interarrival
            list.Add((t, service.Sample(serviceGen)));
        }
        return list;
    }
        // Priority 1 = urgent (probability urgentProbability), warna 2 = normal.
    // Teesra alag LCG stream use hota hai.
    public static List<(double Arrival, double Service, int Priority)> GeneratePrioritized(
        int n, DistributionSpec arrival, DistributionSpec service, long seed,
        double urgentProbability, long a = DefaultA, long b = DefaultB, long m = DefaultM, long? serviceSeed = null)
    {
        if (urgentProbability < 0 || urgentProbability > 1)
            throw new ArgumentException("urgentProbability must be between 0 and 1.");
        var basic = Generate(n, arrival, service, seed, a, b, m);
        var pg = new Lcg((seed + 2_000_029) % m, a, b, m);
        return basic
            .Select(x => (Arrival: x.Arrival, Service: x.Service,
                          Priority: pg.NextR() < urgentProbability ? 1 : 2))
            .ToList();
    }
        // Teacher's method: alag LCG se priority, P = a + floor((b - a + 1) R), R = x / m
    public static List<(double Arrival, double Service, int Priority)> GenerateWithPriorityRange(
        int n, DistributionSpec arrival, DistributionSpec service, long seed,
        long a, long b, long m,
        int pMin, int pMax, long pa, long pb, long pm, long pSeed)
    {
        if (pMin < 1 || pMax < pMin || pMax > 5)
            throw new ArgumentException("Priority range must satisfy 1 <= min <= max <= 5.");
        var basic = Generate(n, arrival, service, seed, a, b, m);
        var pg = new Lcg(pSeed, pa, pb, pm);
        int levels = pMax - pMin + 1;
        return basic.Select(x => (Arrival: x.Arrival, Service: x.Service,
                Priority: Math.Min(pMax, pMin + (int)Math.Floor(levels * pg.NextR()))))
            .ToList();
    }
}