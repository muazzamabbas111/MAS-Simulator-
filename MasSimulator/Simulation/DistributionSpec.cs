using MasSimulator.Randomness;
namespace MasSimulator.Simulation;

public enum DistKind { Exponential, Uniform, Deterministic }

// Ek distribution ka description. Exponential: P1 = mean.
// Uniform: P1 = min, P2 = max. Deterministic: P1 = constant value.
public record DistributionSpec(DistKind Kind, double P1, double P2 = 0)
{
    public static DistributionSpec Exponential(double mean) => new(DistKind.Exponential, mean);
    public static DistributionSpec Uniform(double min, double max) => new(DistKind.Uniform, min, max);
    public static DistributionSpec Deterministic(double value) => new(DistKind.Deterministic, value);

    public double Mean => Kind switch
    {
        DistKind.Exponential => P1,
        DistKind.Uniform => (P1 + P2) / 2,          // PDF p.4: (a+b)/2
        _ => P1
    };

    public double Variance => Kind switch
    {
        DistKind.Exponential => P1 * P1,            // exponential: variance = mean^2
        DistKind.Uniform => (P2 - P1) * (P2 - P1) / 12,   // PDF p.4
        _ => 0
    };

    public void Validate()
    {
        bool ok = Kind switch
        {
            DistKind.Uniform => P1 > 0 && P2 >= P1,
            _ => P1 > 0
        };
        if (!ok) throw new ArgumentException($"Invalid parameters for {Kind} distribution.");
    }

    // R se ek variate. Formulas Variates.cs mein (PDF p.7-8).
    public double Sample(Lcg g) => Kind switch
    {
        DistKind.Exponential => Variates.Exponential(P1, g.NextRPositive()),
        DistKind.Uniform => Variates.Uniform(P1, P2, g.NextR()),
        _ => P1
    };
}