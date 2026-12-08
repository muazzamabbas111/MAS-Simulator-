using MasSimulator.Analytics;
using MasSimulator.Simulation;
using Xunit;

// Ye STATISTICAL tests hain: simulation ka answer theory ke "kareeb" hona chahiye,
// bilkul barabar nahi (randomness ki wajah se). Seed fixed hai, to result har baar same aayega.
public class SimulationVsTheoryTests
{
    private static SimulationResult Run(int n, DistributionSpec a, DistributionSpec s, int servers)
        => Simulator.RunFcfs(InputGenerator.Generate(n, a, s, seed: 12345), servers);

    private static void Close(double expected, double actual, double relTol)
        => Assert.InRange(actual, expected * (1 - relTol), expected * (1 + relTol));

    // lambda = 0.5 (mean interarrival 2), mu = 1, rho = 0.5
    [Fact]
    public void MM1_Simulation_Matches_Theory()
    {
        var th = SingleServerModels.MM1(0.5, 1);
        var r = Run(200000, DistributionSpec.Exponential(2), DistributionSpec.Exponential(1), 1);
        Close(th.Wq!.Value, r.AvgWaiting, 0.10);
        Close(th.W!.Value, r.AvgTurnaround, 0.10);
        Close(th.Lq!.Value, r.AvgQueueLength, 0.10);
        Close(th.Rho, r.Utilization, 0.05);
    }

    // Service Uniform(0.5, 1.5): mean 1, variance 1/12
    [Fact]
    public void MG1_Simulation_Matches_Theory()
    {
        var svc = DistributionSpec.Uniform(0.5, 1.5);
        var th = SingleServerModels.MG1(0.5, 1, svc.Variance);
        var r = Run(200000, DistributionSpec.Exponential(2), svc, 1);
        Close(th.Wq!.Value, r.AvgWaiting, 0.10);
        Close(th.Lq!.Value, r.AvgQueueLength, 0.10);
        Close(th.Rho, r.Utilization, 0.05);
    }

    // lambda = 1.5, mu = 1, c = 2, rho = 0.75
    [Fact]
    public void MMc_Simulation_Matches_Theory()
    {
        var th = MultiServerModels.MMc(1.5, 1, 2);
        var r = Run(300000, DistributionSpec.Exponential(1.0 / 1.5), DistributionSpec.Exponential(1), 2);
        Close(th.Wq!.Value, r.AvgWaiting, 0.10);
        Close(th.W!.Value, r.AvgTurnaround, 0.10);
        Close(th.Lq!.Value, r.AvgQueueLength, 0.10);
        Close(th.Rho, r.Utilization, 0.05);
    }
}