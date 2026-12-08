using MasSimulator.Api;
using Xunit;

public class ReferenceP0Tests
{
    private static AnalyticalRequest R(string model, double ea, double es,
        double va = 0, double vs = 0, int c = 1) => new(model, ea, es, va, vs, c);

    // lambda=10, mu=12, c=2: a = 5/6, rho = 5/12, M/M/2 reference P0 = 7/17
    [Fact]
    public void MGc_ShowsReferenceP0_AndNoOwnP0()
    {
        var r = AnalyticalService.Calculate(R("mgc", 0.1, 1.0 / 12, vs: 0.0001, c: 2));
        Assert.Equal(7.0 / 17, r.ReferenceP0!.Value, 8);
        Assert.Null(r.Metrics.P0);
    }

    // E[A]=10, E[S]=12, c=2: a=1.2, rho=0.6, P0 = 1 / (2.2 + 1.8) = 0.25
    [Fact]
    public void GGc_ReferenceP0_HandCalculation()
    {
        var r = AnalyticalService.Calculate(R("ggc", 10, 12, va: 100, vs: 144, c: 2));
        Assert.Equal(0.25, r.ReferenceP0!.Value, 8);
    }

    [Fact]
    public void ExactAndUnstable_HaveNoReferenceP0()
    {
        Assert.Null(AnalyticalService.Calculate(R("mmc", 1, 1, c: 2)).ReferenceP0);
        Assert.Null(AnalyticalService.Calculate(R("mm1", 10, 8)).ReferenceP0);
        Assert.Null(AnalyticalService.Calculate(R("mgc", 1, 1, vs: 1, c: 1)).ReferenceP0);   // rho = 1, unstable
    }
}