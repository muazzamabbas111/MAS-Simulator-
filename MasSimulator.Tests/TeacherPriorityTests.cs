using MasSimulator.Api;
using MasSimulator.Randomness;
using MasSimulator.Simulation;
using Xunit;

public class TeacherPriorityTests
{
    // Teacher's notebook: A=55, C=9, M=1994, Z0=10112166 -> LCG column 665, 692, 183, 104
    [Fact]
    public void Lcg_Matches_TeacherNotebook()
    {
        var g = new Lcg(10112166, 55, 9, 1994);
        Assert.Equal(665, g.NextInt());
        Assert.Equal(692, g.NextInt());
        Assert.Equal(183, g.NextInt());
        Assert.Equal(104, g.NextInt());
    }

    // Priority column: 2, 2, 1, 1 for range [1, 3]
    [Fact]
    public void Priority_Matches_TeacherNotebook()
    {
        var d = InputGenerator.GenerateWithPriorityRange(4, DistributionSpec.Deterministic(1),
            DistributionSpec.Deterministic(1), 1, InputGenerator.DefaultA, InputGenerator.DefaultB,
            InputGenerator.DefaultM, 1, 3, 55, 9, 1994, 10112166);
        Assert.Equal(new[] { 2, 2, 1, 1 }, d.Select(x => x.Priority).ToArray());
    }

    // Teacher's past paper: one server, A S P = (0,4,2) (1,2,2) (6,5,1) (8,4,1) (10,1,3) (13,4,1)
    // Her table: start 0,4,6,11,19,15 | end 4,6,11,15,20,19 | TA 4,5,5,7,10,6 | W 0,3,0,3,9,2 | R 0,3,0,3,9,2
    [Fact]
    public void PastPaper_Table_Matches()
    {
        var input = new[] { (0.0, 4.0, 2), (1.0, 2.0, 2), (6.0, 5.0, 1),
                            (8.0, 4.0, 1), (10.0, 1.0, 3), (13.0, 4.0, 1) };
        var r = Simulator.Run(input, 1, PriorityMode.NonPreemptive);
        double[] start = { 0, 4, 6, 11, 19, 15 }, end = { 4, 6, 11, 15, 20, 19 };
        double[] ta = { 4, 5, 5, 7, 10, 6 }, w = { 0, 3, 0, 3, 9, 2 };
        for (int i = 0; i < 6; i++)
        {
            Assert.Equal(start[i], r.Patients[i].FirstStart!.Value, 10);
            Assert.Equal(end[i], r.Patients[i].End!.Value, 10);
            Assert.Equal(ta[i], r.Patients[i].Turnaround, 10);
            Assert.Equal(w[i], r.Patients[i].Waiting, 10);
            Assert.Equal(w[i], r.Patients[i].Response, 10);
        }
        Assert.Equal(17.0 / 6, r.AvgWaiting, 10);
        Assert.Equal(37.0 / 6, r.AvgTurnaround, 10);
    }

    [Fact]
    public void Api_UsesTeacherPriorityRange()
    {
        var req = new SimulationRequest(1, 50, new("exponential", 2), new("exponential", 1),
            "nonpreemptive", 0.3, 7, null, null, null, 1, 3, 55, 9, 1994, 10112166);
        var r = SimulationService.Run(req);
        Assert.Equal(new[] { 2, 2, 1, 1 }, r.Patients.Take(4).Select(p => p.Priority).ToArray());
        Assert.All(r.Patients, p => Assert.InRange(p.Priority, 1, 3));
    }

    [Fact]
    public void Api_InvalidPriorityRange_Throws()
    {
        SimulationRequest R(int mn, int mx) => new(1, 20, new("exponential", 2), new("exponential", 1),
            "nonpreemptive", 0.3, 7, null, null, null, mn, mx, 55, 9, 1994, 10112166);
        Assert.Throws<ArgumentException>(() => SimulationService.Run(R(0, 3)));
        Assert.Throws<ArgumentException>(() => SimulationService.Run(R(3, 2)));
        Assert.Throws<ArgumentException>(() => SimulationService.Run(R(1, 6)));
    }
}