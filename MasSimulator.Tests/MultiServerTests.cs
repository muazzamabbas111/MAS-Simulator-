using MasSimulator.Analytics;
using Xunit;

public class MultiServerTests
{
    // c=1 pe M/M/c = M/M/1, aur P(wait) = rho
    [Fact]
    public void MMc_With_c1_EqualsMM1()
    {
        var c1 = MultiServerModels.MMc(0.1, 0.125, 1);
        var m1 = SingleServerModels.MM1(0.1, 0.125);
        Assert.Equal(m1.P0!.Value, c1.P0!.Value, 10);
        Assert.Equal(m1.Lq!.Value, c1.Lq!.Value, 10);
        Assert.Equal(m1.W!.Value, c1.W!.Value, 10);
        Assert.Equal(c1.Rho, c1.PWait!.Value, 10);
    }

    // Mera hand-calculation (PDF ne answer nahi diya): lambda=1, mu=1, c=2
    // a=1, rho=0.5, P0=1/3, Lq=1/3, Wq=1/3, W=4/3, L=4/3, P(wait)=1/3
    [Fact]
    public void MMc_c2_HandCalculation()
    {
        var m = MultiServerModels.MMc(1, 1, 2);
        Assert.Equal(0.5, m.Rho, 10);
        Assert.Equal(1.0 / 3, m.P0!.Value, 10);
        Assert.Equal(1.0 / 3, m.Lq!.Value, 10);
        Assert.Equal(1.0 / 3, m.Wq!.Value, 10);
        Assert.Equal(4.0 / 3, m.W!.Value, 10);
        Assert.Equal(4.0 / 3, m.L!.Value, 10);
        Assert.Equal(1.0 / 3, m.PWait!.Value, 10);
    }

    // Mera hand-calculation: varS=0 (Cs^2=0), Ca^2=1 -> factor 0.5
    // Wq = (1/3)*0.5 = 1/6, Lq = 1/6, W = 7/6, L = 7/6
    [Fact]
    public void MGc_DeterministicService_HandCalculation()
    {
        var m = MultiServerModels.MGc(1, 1, 2, 0);
        Assert.False(m.IsExact);
        Assert.Equal(1.0 / 6, m.Wq!.Value, 10);
        Assert.Equal(1.0 / 6, m.Lq!.Value, 10);
        Assert.Equal(7.0 / 6, m.W!.Value, 10);
        Assert.Equal(7.0 / 6, m.L!.Value, 10);
        Assert.Null(m.PWait);
    }

    // Ca^2 = Cs^2 = 1 pe factor 1 hota hai, to G/G/c = M/M/c
    [Fact]
    public void GGc_With_Ca2Cs2Equal1_EqualsMMc()
    {
        var g = MultiServerModels.GGc(1, 1, 2, 1, 1);
        var e = MultiServerModels.MMc(1, 1, 2);
        Assert.Equal(e.Lq!.Value, g.Lq!.Value, 10);
        Assert.Equal(e.W!.Value, g.W!.Value, 10);
        Assert.False(g.IsExact);
    }

    [Fact]
    public void Unstable_ReturnsWarning_NotNumbers()
    {
        var m = MultiServerModels.MMc(2, 1, 2);   // rho = 1
        Assert.False(m.IsStable);
        Assert.Null(m.Lq);
        Assert.NotNull(m.Message);
    }

    [Fact]
    public void InvalidServerCount_Throws()
        => Assert.Throws<ArgumentException>(() => MultiServerModels.MMc(1, 1, 0));
}