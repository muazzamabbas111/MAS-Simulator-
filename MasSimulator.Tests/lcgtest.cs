using MasSimulator.Randomness;
using Xunit;

public class LcgTests
{
    // PDF p.8 example: m=123, a=5, b=2, x0=73 -> 121, 115, 85, 58
    [Fact]
    public void Matches_PdfWorkedExample()
    {
        var g = new Lcg(seed: 73, a: 5, b: 2, m: 123);
        Assert.Equal(121, g.NextInt());
        Assert.Equal(115, g.NextInt());
        Assert.Equal(85, g.NextInt());
        Assert.Equal(58, g.NextInt());
    }

    [Fact]
    public void R_Equals_X_Over_M()
    {
        var g = new Lcg(73, 5, 2, 123);
        Assert.Equal(121.0 / 123.0, g.NextR(), 10);
    }
}