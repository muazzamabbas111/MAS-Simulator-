using MasSimulator.Simulation;
using Xunit;

public class InputGeneratorTests
{
    // Mera hand-calculation: arrival har 2 min, service 1 min -> arrivals 2,4,6
    [Fact]
    public void Deterministic_HandCalculation()
    {
        var d = InputGenerator.Generate(3, DistributionSpec.Deterministic(2),
                                        DistributionSpec.Deterministic(1), seed: 1);
        Assert.Equal(new[] { 2.0, 4.0, 6.0 }, d.Select(x => x.Arrival).ToArray());
        Assert.All(d, x => Assert.Equal(1.0, x.Service));
    }

    [Fact]
    public void SameSeed_GivesSameOutput()
    {
        var a = DistributionSpec.Exponential(2);
        var s = DistributionSpec.Exponential(1);
        Assert.Equal(InputGenerator.Generate(50, a, s, 7), InputGenerator.Generate(50, a, s, 7));
    }

    [Fact]
    public void DifferentSeed_GivesDifferentOutput()
    {
        var a = DistributionSpec.Exponential(2);
        var s = DistributionSpec.Exponential(1);
        Assert.NotEqual(InputGenerator.Generate(50, a, s, 7), InputGenerator.Generate(50, a, s, 8));
    }

    // Statistical check: 100000 samples ka mean, theoretical mean ke 3% ke andar
    [Fact]
    public void Exponential_SampleMeans_AreClose()
    {
        var d = InputGenerator.Generate(100000, DistributionSpec.Exponential(2),
                                        DistributionSpec.Exponential(0.5), seed: 11);
        Assert.InRange(d[^1].Arrival / 100000, 1.94, 2.06);       // interarrival mean ~ 2
        Assert.InRange(d.Average(x => x.Service), 0.485, 0.515);  // service mean ~ 0.5
    }

    [Fact]
    public void Uniform_StaysInRange_AndMeanIsClose()
    {
        var d = InputGenerator.Generate(100000, DistributionSpec.Exponential(2),
                                        DistributionSpec.Uniform(7, 9), seed: 5);
        Assert.All(d, x => Assert.InRange(x.Service, 7.0, 9.0));
        Assert.InRange(d.Average(x => x.Service), 7.95, 8.05);
    }

    // PDF p.4: Uniform(7,9): mean 8, variance (9-7)^2/12 = 1/3
    [Fact]
    public void Spec_MeanAndVariance()
    {
        var u = DistributionSpec.Uniform(7, 9);
        Assert.Equal(8.0, u.Mean, 10);
        Assert.Equal(1.0 / 3, u.Variance, 10);
        Assert.Equal(16.0, DistributionSpec.Exponential(4).Variance, 10);
        Assert.Equal(0.0, DistributionSpec.Deterministic(3).Variance, 10);
    }

    [Fact]
    public void InvalidDistribution_Throws()
        => Assert.Throws<ArgumentException>(() => InputGenerator.Generate(
            5, DistributionSpec.Exponential(0), DistributionSpec.Exponential(1), 1));

    [Fact]
    public void ZeroPatients_Throws()
        => Assert.Throws<ArgumentException>(() => InputGenerator.Generate(
            0, DistributionSpec.Exponential(1), DistributionSpec.Exponential(1), 1));
}