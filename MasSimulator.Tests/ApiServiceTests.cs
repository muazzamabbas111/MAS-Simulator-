using MasSimulator.Api;
using MasSimulator.Simulation;
using Xunit;

public class ApiServiceTests
{
    private static SimulationRequest Req(string priority = "none", int servers = 2,
        int patients = 2000, DistributionDto? arrival = null, DistributionDto? service = null,
        double urgent = 0.3, long seed = 42)
        => new(servers, patients, arrival ?? new("exponential", 0.625),
               service ?? new("exponential", 1), priority, urgent, seed, null, null, null);

    // API ka answer seedha engine chalane ke barabar hona chahiye
    [Fact]
    public void Response_Matches_DirectEngineRun()
    {
        var resp = SimulationService.Run(Req());
        var input = InputGenerator.Generate(2000, DistributionSpec.Exponential(0.625),
                                            DistributionSpec.Exponential(1), 42);
        var direct = Simulator.RunFcfs(input, 2);
        Assert.Equal(direct.AvgWaiting, resp.Metrics.AvgWaiting, 10);
        Assert.Equal(direct.AvgQueueLength, resp.Metrics.AvgQueueLength, 10);
        Assert.Equal(direct.Utilization, resp.Metrics.Utilization, 10);
        Assert.Equal(2000, resp.Patients.Count);
    }

    [Fact]
    public void Theory_Is_Shown_For_MM2()
    {
        var resp = SimulationService.Run(Req());
        Assert.Equal("M/M/2", resp.Model);
        Assert.NotNull(resp.Theory);
        Assert.Equal("M/M/2", resp.Theory!.Model);
        Assert.True(resp.Theory.IsExact);
    }

    [Fact]
    public void ModelLabels_FollowDistributions()
    {
        var mg1 = SimulationService.Run(Req(servers: 1, patients: 100,
            arrival: new("exponential", 2), service: new("uniform", 0.5, 1.5)));
        Assert.Equal("M/G/1", mg1.Theory!.Model);
        Assert.True(mg1.Theory.IsExact);

        var gg1 = SimulationService.Run(Req(servers: 1, patients: 100,
            arrival: new("uniform", 1, 3), service: new("exponential", 1)));
        Assert.Equal("G/G/1", gg1.Theory!.Model);
        Assert.False(gg1.Theory.IsExact);
    }

    [Fact]
    public void PriorityModes_HaveNoTheory_ButHaveNote()
    {
        foreach (var p in new[] { "nonpreemptive", "preemptive" })
        {
            var resp = SimulationService.Run(Req(p, patients: 500));
            Assert.Null(resp.Theory);
            Assert.Contains(resp.Notes, n => n.Contains("priority"));
        }
    }

    [Fact]
    public void Graphs_Satisfy_Invariants()
    {
        var resp = SimulationService.Run(Req("preemptive", patients: 1000));
        var g = resp.Graphs;
        Assert.Equal(1000, g.CumulativeArrivals.Count);
        Assert.Equal(1000, g.CumulativeArrivals[^1].Y);
        Assert.Equal(resp.Metrics.AvgWaiting, g.AvgWaitingVsTime[^1].Y, 8);
        Assert.Equal(resp.Metrics.AvgTurnaround, g.AvgTurnaroundVsTime[^1].Y, 8);
        foreach (var series in new[] { g.AvgWaitingVsTime, g.CumulativeArrivals,
                                       g.AvgTurnaroundVsTime, g.QueueLength })
            for (int i = 1; i < series.Count; i++)
                Assert.True(series[i].X >= series[i - 1].X);
        Assert.All(g.QueueLength, q => Assert.True(q.Y >= 0));
    }

    [Fact]
    public void Preemptive_Response_ContainsInterruptedSegments()
    {
        var resp = SimulationService.Run(Req("preemptive"));
        Assert.Contains(resp.Segments, s => s.Interrupted);
        Assert.Contains(resp.Log, l => l.Type == "ServiceInterrupt");
        Assert.Contains(resp.Log, l => l.Type == "ServiceResume");
    }

    [Fact]
    public void SameRequest_GivesSameResponse()
    {
        var a = SimulationService.Run(Req("nonpreemptive", patients: 500));
        var b = SimulationService.Run(Req("nonpreemptive", patients: 500));
        Assert.Equal(a.Metrics, b.Metrics);
        Assert.Equal(a.Segments, b.Segments);
    }

    [Fact]
    public void InvalidRequests_Throw()
    {
        Assert.Throws<ArgumentException>(() => SimulationService.Run(Req(patients: 0)));
        Assert.Throws<ArgumentException>(() => SimulationService.Run(Req(patients: 20001)));
        Assert.Throws<ArgumentException>(() => SimulationService.Run(Req(servers: 0)));
        Assert.Throws<ArgumentException>(() => SimulationService.Run(Req(priority: "random")));
        Assert.Throws<ArgumentException>(() => SimulationService.Run(Req(urgent: 1.5)));
        Assert.Throws<ArgumentException>(() => SimulationService.Run(Req(seed: -1)));
        Assert.Throws<ArgumentException>(() =>
            SimulationService.Run(Req(arrival: new("gamma", 1))));
        Assert.Throws<ArgumentException>(() =>
            SimulationService.Run(Req(service: new("exponential", 0))));
        Assert.Throws<ArgumentException>(() =>
            SimulationService.Run(Req(arrival: new("uniform", 3, 1))));
        Assert.Throws<ArgumentException>(() =>
            SimulationService.Run(Req() with { Arrival = null! }));
    }

    [Fact]
    public void UnstableSystem_StillSimulates_ButTheoryWarns()
    {
        var resp = SimulationService.Run(Req(servers: 1, patients: 500,
            arrival: new("exponential", 0.5), service: new("exponential", 1)));
        Assert.False(resp.Theory!.IsStable);
        Assert.Null(resp.Theory.Lq);
        Assert.Contains(resp.Notes, n => n.Contains("unstable"));
        Assert.Equal(500, resp.Patients.Count);
    }

    [Fact]
    public void ByPriority_CountsAddUp_AndNoPriorityMeansAllOnes()
    {
        var pr = SimulationService.Run(Req("preemptive", patients: 1000));
        Assert.Equal(2, pr.ByPriority.Count);
        Assert.Equal(1000, pr.ByPriority.Sum(x => x.Count));

        var none = SimulationService.Run(Req("none", patients: 300));
        Assert.All(none.Patients, p => Assert.Equal(1, p.Priority));
        Assert.Single(none.ByPriority);
    }

    [Fact]
    public void InvalidLcgParameters_Throw()
    {
        Assert.Throws<ArgumentException>(() => SimulationService.Run(Req() with { LcgM = 1 }));
        Assert.Throws<ArgumentException>(() =>
            SimulationService.Run(Req() with { LcgA = long.MaxValue }));
    }

    [Fact]
    public void CustomLcg_IsAccepted()
    {
        var resp = SimulationService.Run(Req(patients: 200) with
            { LcgA = 1103515245, LcgB = 12345, LcgM = 2147483648 });
        Assert.Equal(200, resp.Patients.Count);
    }
}