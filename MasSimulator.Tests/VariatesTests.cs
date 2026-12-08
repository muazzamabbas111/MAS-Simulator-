using MasSimulator.Randomness;
using Xunit;

public class VariatesTests
{
    // PDF p.7: 10 + 5(0.6733) = 13.37
    [Fact]
    public void Uniform_Matches_PdfExample()
        => Assert.Equal(13.37, Variates.Uniform(10, 15, 0.6733), 2);

    // PDF p.8: sorted 0.80,1.24,1.45,1.83,2.76 with R=0.71 -> about 1.66
    [Fact]
    public void Empirical_Matches_PdfExample()
    {
        var obs = new[] { 0.80, 1.24, 1.45, 1.83, 2.76 };
        Assert.Equal(1.66, Variates.Empirical(obs, 0.80, 0.71), 2);
    }

    // R = e^-1 -> ln R = -1, isliye T = mean
    [Fact]
    public void Exponential_Returns_Mean_At_R_EtoMinus1()
        => Assert.Equal(15.0, Variates.Exponential(15, Math.Exp(-1)), 10);

    [Fact]
    public void Exponential_Rejects_R_Zero()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Variates.Exponential(15, 0.0));

    // Ye test PDF se nahi, mera hisaab hai (pehla interval, lowerBound=0.5)
    [Fact]
    public void Empirical_FirstInterval_UsesLowerBound()
    {
        var obs = new[] { 0.80, 1.24, 1.45, 1.83, 2.76 };
        Assert.Equal(0.65, Variates.Empirical(obs, 0.5, 0.1), 6);
    }
}