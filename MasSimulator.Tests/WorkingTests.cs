using System.Globalization;
using MasSimulator.Api;
using Xunit;

public class WorkingTests
{
    private static AnalyticalRequest R(string model, double ea, double es,
        double va = 0, double vs = 0, int c = 1) => new(model, ea, es, va, vs, c);

    // Line ka aakhri "= value" parse karta hai
    private static double Val(List<string> w, string prefix)
    {
        var line = w.First(l => l.StartsWith(prefix));
        return double.Parse(line[(line.LastIndexOf("= ") + 2)..], CultureInfo.InvariantCulture);
    }

    [Fact]
    public void MM1_Working_HandCalculation()
    {
        var w = AnalyticalService.Calculate(R("mm1", 10, 8)).Working!;
        Assert.Equal(0.8, Val(w, "ρ ="), 5);
        Assert.Equal(3.2, Val(w, "Lq ="), 5);
        Assert.Equal(32.0, Val(w, "Wq ="), 5);
        Assert.Equal(40.0, Val(w, "W ="), 5);
        Assert.Equal(4.0, Val(w, "L ="), 5);
        Assert.Equal(0.2, Val(w, "Idle"), 5);
    }

    // lambda=10, mu=12, c=2, variance 0.0001: M/M/2 reference P0 = 7/17, Wq(M/M/2) = 25/1428
    [Fact]
    public void MGc_Working_HandCalculation()
    {
        var w = AnalyticalService.Calculate(R("mgc", 0.1, 1.0 / 12, vs: 0.0001, c: 2)).Working!;
        Assert.Equal(5.0 / 12, Val(w, "ρ ="), 5);
        Assert.Equal(0.0144, Val(w, "Cs² ="), 5);
        Assert.Equal(7.0 / 17, Val(w, "P0 ="), 5);
        Assert.Equal(0.175070, Val(w, "Lq(M/M/2)"), 5);
        Assert.Equal(0.008880, Val(w, "Wq ≈"), 5);
        Assert.Equal(0.092213, Val(w, "W ="), 5);
        Assert.Equal(0.922129, Val(w, "L ="), 5);
    }

    [Fact]
    public void GG1_Working_HasVariabilityAndMarchalLines()
    {
        var w = AnalyticalService.Calculate(R("gg1", 10, 8, va: 100, vs: 64)).Working!;
        Assert.Equal(1.0, Val(w, "Ca² ="), 5);
        Assert.Equal(1.0, Val(w, "Cs² ="), 5);
        Assert.Equal(3.2, Val(w, "Marchal"), 5);
    }

    // lambda=1, mu=1, c=2: sum = 2, last term = 1, P0 = 1/3, Lq = Wq = 1/3, W = L = 4/3
    [Fact]
    public void MMc_Working_HandCalculation()
    {
        var w = AnalyticalService.Calculate(R("mmc", 1, 1, c: 2)).Working!;
        Assert.Equal(2.0, Val(w, "Σ"), 5);
        Assert.Equal(1.0, Val(w, "aᶜ"), 5);
        Assert.Equal(1.0 / 3, Val(w, "P0 ="), 5);
        Assert.Equal(1.0 / 3, Val(w, "Lq ="), 5);
        Assert.Equal(1.0 / 3, Val(w, "Wq ="), 5);
        Assert.Equal(4.0 / 3, Val(w, "W ="), 5);
        Assert.Equal(4.0 / 3, Val(w, "L ="), 5);
        Assert.Equal(0.5, Val(w, "Idle"), 5);
    }

    [Fact]
    public void Unstable_Working_StopsAfterRho()
    {
        var w = AnalyticalService.Calculate(R("mm1", 5, 8)).Working!;
        Assert.Equal(4, w.Count);
        Assert.Contains("not valid", w[^1]);
    }

    // Har model: Idle line maujood, aur working ka L table ke L ke barabar
    [Fact]
    public void AllModels_HaveIdle_AndConsistentL()
    {
        var reqs = new[]
        {
            R("mm1", 10, 8), R("mg1", 10, 8, vs: 1), R("gg1", 10, 8, va: 100, vs: 64),
            R("mmc", 1, 1, c: 2), R("mgc", 10, 12, vs: 144, c: 2), R("ggc", 1, 1, va: 1, vs: 1, c: 2)
        };
        foreach (var q in reqs)
        {
            var r = AnalyticalService.Calculate(q);
            Assert.Contains(r.Working!, l => l.StartsWith("Idle"));
            Assert.Equal(r.Metrics.L!.Value, Val(r.Working!, "L ="), 5);
            Assert.Equal(r.Metrics.W!.Value, Val(r.Working!, "W ="), 5);
        }
    }
}