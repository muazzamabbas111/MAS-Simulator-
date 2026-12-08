using MasSimulator.Api;
using Xunit;

public class AnalyticalServiceTests
{
    private static AnalyticalRequest R(string model, double ea, double es,
        double va = 0, double vs = 0, int c = 1) => new(model, ea, es, va, vs, c);

    // PDF p.3 inputs: E[A]=10, E[S]=8 -> lambda=0.1, mu=0.125
    [Fact]
    public void MM1_CourseExample()
    {
        var r = AnalyticalService.Calculate(R("mm1", 10, 8));
        Assert.Equal(0.8, r.Metrics.Rho, 10);
        Assert.Equal(0.2, r.Metrics.P0!.Value, 10);
        Assert.Equal(3.2, r.Metrics.Lq!.Value, 10);
        Assert.Equal(40.0, r.Metrics.W!.Value, 10);
        Assert.True(r.Metrics.IsExact);
        Assert.Equal(1.0, r.Ca2!.Value, 10);
        Assert.Equal(1.0, r.Cs2!.Value, 10);
    }

    [Fact]
    public void MMc_AcceptsSlashNotation_AndReturnsServersAndOfferedTraffic()
    {
        var r = AnalyticalService.Calculate(R("M/M/c", 1, 1, c: 2));
        Assert.Equal("M/M/2", r.Metrics.Model);
        Assert.Equal(2, r.Servers);
        Assert.Equal(1.0, r.OfferedTraffic, 10);
        Assert.Equal(1.0 / 3, r.Metrics.Lq!.Value, 10);
        Assert.Equal(1.0 / 3, r.Metrics.PWait!.Value, 10);
    }

    // Uniform(7,9): variance 4/12, Cs^2 = (1/3) / 8^2 = 1/192
    [Fact]
    public void MG1_UniformService()
    {
        var r = AnalyticalService.Calculate(R("mg1", 10, 8, vs: 4.0 / 12));
        Assert.Equal(1.608333333, r.Metrics.Lq!.Value, 6);
        Assert.Equal(1.0 / 192, r.Cs2!.Value, 10);
        Assert.Equal(1.0, r.Ca2!.Value, 10);
        Assert.True(r.Metrics.IsExact);
    }

    // Ca^2 = Cs^2 = 1 pe Marchal formula M/M/1 ban jata hai
    [Fact]
    public void GG1_WithUnitVariability_EqualsMM1()
    {
        var g = AnalyticalService.Calculate(R("gg1", 10, 8, va: 100, vs: 64));
        Assert.Equal(3.2, g.Metrics.Lq!.Value, 10);
        Assert.Equal(1.0, g.Ca2!.Value, 10);
        Assert.Equal(1.0, g.Cs2!.Value, 10);
        Assert.False(g.Metrics.IsExact);
        Assert.Null(g.Metrics.P0);
    }

    [Fact]
    public void GGc_WithUnitVariability_EqualsMMc()
    {
        var g = AnalyticalService.Calculate(R("ggc", 1, 1, va: 1, vs: 1, c: 2));
        Assert.Equal(1.0 / 3, g.Metrics.Lq!.Value, 10);
        Assert.False(g.Metrics.IsExact);
    }

    // lambda=1, mu=1, c=2, varS=0 -> Wq = (1/3)*(1+0)/2 = 1/6
    [Fact]
    public void MGc_DeterministicService()
    {
        var r = AnalyticalService.Calculate(R("mgc", 1, 1, vs: 0, c: 2));
        Assert.Equal(1.0 / 6, r.Metrics.Lq!.Value, 10);
        Assert.Equal(1.0, r.Ca2!.Value, 10);
        Assert.Equal(0.0, r.Cs2!.Value, 10);
        Assert.Null(r.Metrics.PWait);
    }

    [Fact]
    public void UnstableSystem_GivesWarning_NotNumbers()
    {
        var r = AnalyticalService.Calculate(R("mm1", 5, 8));    // rho = 1.6
        Assert.False(r.Metrics.IsStable);
        Assert.Null(r.Metrics.Lq);
        Assert.NotNull(r.Metrics.Message);
        Assert.Equal(1.6, r.Metrics.Rho, 10);
    }

    // Single-server models mein servers aur unrelated variances ignore hote hain
    [Fact]
    public void SingleServerModels_IgnoreServersAndUnusedVariances()
    {
        var r = AnalyticalService.Calculate(R("mg1", 10, 8, va: -5, vs: 1, c: 0));
        Assert.Equal(1, r.Servers);
        Assert.Equal("M/G/1", r.Metrics.Model);
    }

    [Fact]
    public void InvalidInputs_Throw()
    {
        Assert.Throws<ArgumentException>(() => AnalyticalService.Calculate(null!));
        Assert.Throws<ArgumentException>(() => AnalyticalService.Calculate(R("xyz", 1, 1)));
        Assert.Throws<ArgumentException>(() => AnalyticalService.Calculate(R(null!, 1, 1)));
        Assert.Throws<ArgumentException>(() => AnalyticalService.Calculate(R("mm1", 0, 1)));
        Assert.Throws<ArgumentException>(() => AnalyticalService.Calculate(R("mm1", 1, -1)));
        Assert.Throws<ArgumentException>(() => AnalyticalService.Calculate(R("mmc", 1, 1, c: 0)));
        Assert.Throws<ArgumentException>(() => AnalyticalService.Calculate(R("mmc", 1, 1, c: 21)));
        Assert.Throws<ArgumentException>(() => AnalyticalService.Calculate(R("mg1", 1, 1, vs: -1)));
        Assert.Throws<ArgumentException>(() => AnalyticalService.Calculate(R("gg1", 1, 1, va: -1, vs: 1)));
    }

    [Fact]
    public void Notes_LabelApproximationsAndExactModels()
    {
        bool Mentions(AnalyticalResponse r) =>
            r.Notes.Any(n => n.Contains("approximation", StringComparison.OrdinalIgnoreCase));
        Assert.False(Mentions(AnalyticalService.Calculate(R("mm1", 10, 8))));
        Assert.False(Mentions(AnalyticalService.Calculate(R("mg1", 10, 8, vs: 1))));
        Assert.False(Mentions(AnalyticalService.Calculate(R("mmc", 1, 1, c: 2))));
        Assert.True(Mentions(AnalyticalService.Calculate(R("gg1", 10, 8, va: 1, vs: 1))));
        Assert.True(Mentions(AnalyticalService.Calculate(R("mgc", 1, 1, vs: 1, c: 2))));
        Assert.True(Mentions(AnalyticalService.Calculate(R("ggc", 1, 1, va: 1, vs: 1, c: 2))));
    }
}