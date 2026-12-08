using MasSimulator.Simulation;
using Xunit;

public class PriorityTests
{
    // P1(arr 0, svc 5, pri 2), P2(1, 2, pri 2), P3(2, 1, pri 1 = urgent)
    private static readonly (double, double, int)[] Input =
        { (0.0, 5.0, 2), (1.0, 2.0, 2), (2.0, 1.0, 1) };

    // Non-preemptive: P1 0-5, phir urgent P3 5-6, phir P2 6-8
    // WT: P1 0, P2 (8-1)-2=5, P3 (6-2)-1=3. Avg = 8/3
    [Fact]
    public void NonPreemptive_UrgentGoesFirstInQueue()
    {
        var r = Simulator.Run(Input, 1, PriorityMode.NonPreemptive);
        Assert.Equal(5.0, r.Patients[0].End!.Value, 10);
        Assert.Equal(8.0, r.Patients[1].End!.Value, 10);
        Assert.Equal(6.0, r.Patients[2].End!.Value, 10);
        Assert.Contains(new ServiceSegment(1, 1, 0, 5), r.Segments);
        Assert.Contains(new ServiceSegment(1, 3, 5, 6), r.Segments);
        Assert.Contains(new ServiceSegment(1, 2, 6, 8), r.Segments);
        Assert.Equal(8.0 / 3, r.AvgWaiting, 10);
        Assert.Equal(5.0, r.Patients[1].Response, 10);
        Assert.Equal(3.0, r.Patients[2].Response, 10);
        Assert.DoesNotContain(r.Segments, s => s.Interrupted);
    }

    // Preemptive: t=2 pe P3 aata hai, P1 ruk jata hai (remaining 5-2=3).
    // P3 2-3, phir P1 resume 3-6 (original arrival 0 < P2 ka 1), phir P2 6-8
    // WT: P1 6-5=1, P2 (8-1)-2=5, P3 0. Avg = 2
    // Queue area = 1*1 + 2*1 + 1*3 = 6, T=8 -> Lq = 0.75. Server hamesha busy.
    [Fact]
    public void Preemptive_InterruptsAndResumes()
    {
        var r = Simulator.Run(Input, 1, PriorityMode.Preemptive);
        Assert.Contains(new ServiceSegment(1, 1, 0, 2, true), r.Segments);
        Assert.Contains(new ServiceSegment(1, 3, 2, 3), r.Segments);
        Assert.Contains(new ServiceSegment(1, 1, 3, 6), r.Segments);
        Assert.Contains(new ServiceSegment(1, 2, 6, 8), r.Segments);
        Assert.Equal(1, r.Patients[0].Interruptions);
        Assert.Equal(6.0, r.Patients[0].End!.Value, 10);
        Assert.Equal(3.0, r.Patients[2].End!.Value, 10);
        Assert.Equal(2.0, r.AvgWaiting, 10);
        Assert.Equal(8.0, r.TotalTime, 10);
        Assert.Equal(0.75, r.AvgQueueLength, 10);
        Assert.Equal(1.0, r.Utilization, 10);
        Assert.Contains(new EventLogEntry(2.0, "ServiceInterrupt", 1, 1), r.Log);
        Assert.Contains(new EventLogEntry(3.0, "ServiceResume", 1, 1), r.Log);
    }

    // Rukka hua patient original departure time ke BAAD resume ho: purana event ignore hona chahiye.
    // P1(0, 3, pri 2), P2(1, 5, pri 1): P1 0-1, P2 1-6, P1 resume 6-8 (remaining 2).
    // Agar stale event ignore na ho to P1 galti se t=3 pe khatam ho jata.
    [Fact]
    public void Preemptive_StaleDeparture_IsIgnored()
    {
        var r = Simulator.Run(new[] { (0.0, 3.0, 2), (1.0, 5.0, 1) }, 1, PriorityMode.Preemptive);
        Assert.Contains(new ServiceSegment(1, 1, 0, 1, true), r.Segments);
        Assert.Contains(new ServiceSegment(1, 2, 1, 6), r.Segments);
        Assert.Contains(new ServiceSegment(1, 1, 6, 8), r.Segments);
        Assert.Equal(8.0, r.Patients[0].End!.Value, 10);
        Assert.Equal(8.0, r.TotalTime, 10);
        Assert.Equal(5.0, r.Patients[0].Waiting, 10);   // TA 8 - S 3
    }

    // 2 servers: P1(0,10,p2), P2(1,10,p2), P3(2,2,p1). t=2 pe dono busy, barabar priority:
    // server 2 wala (P2) roka jata hai. P2 remaining = 10-1 = 9. P3 server2 pe 2-4, P2 resume 4-13.
    [Fact]
    public void Preemptive_TwoServers_VictimIsHighestServerNumber()
    {
        var r = Simulator.Run(new[] { (0.0, 10.0, 2), (1.0, 10.0, 2), (2.0, 2.0, 1) },
                              2, PriorityMode.Preemptive);
        Assert.Contains(new ServiceSegment(1, 1, 0, 10), r.Segments);
        Assert.Contains(new ServiceSegment(2, 2, 1, 2, true), r.Segments);
        Assert.Contains(new ServiceSegment(2, 3, 2, 4), r.Segments);
        Assert.Contains(new ServiceSegment(2, 2, 4, 13), r.Segments);
        Assert.Equal(0, r.Patients[0].Interruptions);
        Assert.Equal(1, r.Patients[1].Interruptions);
    }

    // Barabar priority wale ek doosre ko nahi rokte
    [Fact]
    public void Preemptive_EqualPriority_NeverInterrupts()
    {
        var r = Simulator.Run(new[] { (0.0, 5.0, 2), (1.0, 1.0, 2) }, 1, PriorityMode.Preemptive);
        Assert.DoesNotContain(r.Segments, s => s.Interrupted);
        Assert.Contains(new ServiceSegment(1, 1, 0, 5), r.Segments);
        Assert.Contains(new ServiceSegment(1, 2, 5, 6), r.Segments);
    }

    // Mode None priority ignore karta hai: P2 pehle, P3 baad mein (FCFS)
    [Fact]
    public void ModeNone_IgnoresPriority()
    {
        var r = Simulator.Run(Input, 1, PriorityMode.None);
        Assert.Equal(5.0, r.Patients[0].End!.Value, 10);
        Assert.Equal(7.0, r.Patients[1].End!.Value, 10);
        Assert.Equal(8.0, r.Patients[2].End!.Value, 10);
    }

    // Same priority mein FIFO (non-preemptive): P2 pehle, P3 baad mein
    [Fact]
    public void SamePriority_IsFifo()
    {
        var r = Simulator.Run(new[] { (0.0, 5.0, 2), (1.0, 1.0, 2), (2.0, 1.0, 2) },
                              1, PriorityMode.NonPreemptive);
        Assert.Equal(6.0, r.Patients[1].End!.Value, 10);
        Assert.Equal(7.0, r.Patients[2].End!.Value, 10);
    }

    // Random data pe invariants: har patient ke segments ka total = uski service,
    // koi server ya patient overlap nahi karta, End = aakhri segment ka end.
    [Theory]
    [InlineData(PriorityMode.None)]
    [InlineData(PriorityMode.NonPreemptive)]
    [InlineData(PriorityMode.Preemptive)]
    public void RandomRun_KeepsInvariants(PriorityMode mode)
    {
        var input = InputGenerator.GeneratePrioritized(
            3000, DistributionSpec.Exponential(1.0 / 1.6), DistributionSpec.Exponential(1),
            seed: 99, urgentProbability: 0.3);
        var r = Simulator.Run(input, 2, mode);

        foreach (var p in r.Patients)
        {
            var segs = r.Segments.Where(s => s.PatientId == p.Id).OrderBy(s => s.Start).ToList();
            Assert.Equal(p.Service, segs.Sum(s => s.End - s.Start), 6);
            Assert.Equal(segs.Max(s => s.End), p.End!.Value, 9);
            Assert.True(segs.Min(s => s.Start) >= p.Arrival - 1e-9);
            for (int i = 1; i < segs.Count; i++)
                Assert.True(segs[i].Start >= segs[i - 1].End - 1e-9);
        }
        foreach (var g in r.Segments.GroupBy(s => s.Server))
        {
            var segs = g.OrderBy(s => s.Start).ToList();
            for (int i = 1; i < segs.Count; i++)
                Assert.True(segs[i].Start >= segs[i - 1].End - 1e-9);
        }
        if (mode != PriorityMode.Preemptive)
            Assert.DoesNotContain(r.Segments, s => s.Interrupted);
        for (int i = 1; i < r.Log.Count; i++)
            Assert.True(r.Log[i].Time >= r.Log[i - 1].Time);
    }

    // Statistical: priority mein urgent ka average wait normal se kam hona chahiye,
    // aur preemptive mein non-preemptive se bhi kam.
    [Fact]
    public void Urgent_WaitsLess_AndPreemptiveHelpsMore()
    {
        var input = InputGenerator.GeneratePrioritized(
            5000, DistributionSpec.Exponential(1.0 / 1.6), DistributionSpec.Exponential(1),
            seed: 99, urgentProbability: 0.3);
        double Avg(SimulationResult r, int pri) =>
            r.Patients.Where(p => p.Priority == pri).Average(p => p.Waiting);

        var np = Simulator.Run(input, 2, PriorityMode.NonPreemptive);
        var pr = Simulator.Run(input, 2, PriorityMode.Preemptive);

        Assert.True(Avg(np, 1) < Avg(np, 2));
        Assert.True(Avg(pr, 1) < Avg(pr, 2));
        Assert.True(Avg(pr, 1) < Avg(np, 1));
    }

    [Fact]
    public void GeneratePrioritized_SameSeed_SameOutput()
    {
        var a = DistributionSpec.Exponential(2);
        var s = DistributionSpec.Exponential(1);
        Assert.Equal(InputGenerator.GeneratePrioritized(100, a, s, 7, 0.3),
                     InputGenerator.GeneratePrioritized(100, a, s, 7, 0.3));
    }

    [Fact]
    public void GeneratePrioritized_UrgentFraction_IsClose()
    {
        var d = InputGenerator.GeneratePrioritized(
            100000, DistributionSpec.Exponential(2), DistributionSpec.Exponential(1), 3, 0.2);
        Assert.InRange(d.Count(x => x.Priority == 1) / 100000.0, 0.19, 0.21);
    }

    [Fact]
    public void GeneratePrioritized_KeepsArrivalsAndServices()
    {
        var a = DistributionSpec.Exponential(2);
        var s = DistributionSpec.Exponential(1);
        var basic = InputGenerator.Generate(200, a, s, 5);
        var pri = InputGenerator.GeneratePrioritized(200, a, s, 5, 0.5);
        Assert.Equal(basic.Select(x => x.Arrival), pri.Select(x => x.Arrival));
        Assert.Equal(basic.Select(x => x.Service), pri.Select(x => x.Service));
    }

    [Fact]
    public void GeneratePrioritized_InvalidProbability_Throws()
        => Assert.Throws<ArgumentException>(() => InputGenerator.GeneratePrioritized(
            5, DistributionSpec.Exponential(1), DistributionSpec.Exponential(1), 1, 1.5));
}