using MasSimulator.Analytics;
using Xunit;

public class SingleServerTests
{
    // PDF p.3 example: mean interarrival 10, mean service 8 -> lambda=1/10, mu=1/8
    // Neeche ke numbers mera apna hand-calculation hain (PDF ne answers nahi diye).
    [Fact]
    public void MM1_HandCalculation()
    {
        var m = SingleServerModels.MM1(1.0 / 10, 1.0 / 8);
        Assert.Equal(0.8, m.Rho, 10);
        Assert.Equal(0.2, m.P0!.Value, 10);
        Assert.Equal(3.2, m.Lq!.Value, 10);
        Assert.Equal(32.0, m.Wq!.Value, 10);
        Assert.Equal(40.0, m.W!.Value, 10);
        Assert.Equal(4.0, m.L!.Value, 10);
    }

    // Uniform(7,9): variance = (9-7)^2/12 = 1/3 (PDF p.4), mera hand-calculation
    [Fact]
    public void MG1_Uniform_7_9()
    {
        var m = SingleServerModels.MG1(1.0 / 10, 1.0 / 8, 4.0 / 12);
        Assert.Equal(1.608333333, m.Lq!.Value, 6);
        Assert.Equal(16.08333333, m.Wq!.Value, 5);
        Assert.Equal(24.08333333, m.W!.Value, 5);
        Assert.Equal(2.408333333, m.L!.Value, 6);
    }

    // Exponential service: variance = mean^2 = 64, to M/G/1 = M/M/1 hona chahiye
    [Fact]
    public void MG1_ExponentialService_EqualsMM1()
    {
        var g = SingleServerModels.MG1(0.1, 0.125, 64);
        var e = SingleServerModels.MM1(0.1, 0.125);
        Assert.Equal(e.Lq!.Value, g.Lq!.Value, 10);
    }

    // Ca^2 = Cs^2 = 1 pe Marchal formula M/M/1 mein simplify ho jata hai
    [Fact]
    public void GG1_WithCa2Cs2Equal1_EqualsMM1()
    {
        var g = SingleServerModels.GG1(0.1, 0.125, 100, 64);
        var e = SingleServerModels.MM1(0.1, 0.125);
        Assert.Equal(e.Lq!.Value, g.Lq!.Value, 10);
        Assert.False(g.IsExact);
    }

    [Fact]
    public void Unstable_ReturnsWarning_NotNumbers()
    {
        var m = SingleServerModels.MM1(0.2, 0.125);
        Assert.False(m.IsStable);
        Assert.Null(m.Lq);
        Assert.NotNull(m.Message);
    }
}