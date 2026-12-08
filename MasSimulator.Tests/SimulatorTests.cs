using MasSimulator.Simulation;
using Xunit;

public class SimulatorTests
{
    // Arrivals 0,1,2; service 3,2,1; 1 server
    // P1: 0-3, P2: 3-5, P3: 5-6. WT = 0,2,3. TA = 3,4,4. T = 6
    // Queue area = 1 + 2 + 2 = 5 -> Lq = 5/6. Server hamesha busy -> util = 1
    [Fact]
    public void SingleServer_HandCalculation()
    {
        var r = Simulator.RunFcfs(new[] { (0.0, 3.0), (1.0, 2.0), (2.0, 1.0) }, 1);
        Assert.Equal(6.0, r.TotalTime, 10);
        Assert.Equal(5.0 / 3, r.AvgWaiting, 10);
        Assert.Equal(11.0 / 3, r.AvgTurnaround, 10);
        Assert.Equal(5.0 / 3, r.AvgResponse, 10);
        Assert.Equal(5.0 / 6, r.AvgQueueLength, 10);
        Assert.Equal(1.0, r.Utilization, 10);
        Assert.Equal(1.0, r.Patients[1].Interarrival, 10);
    }

    // Arrivals 0,10; service 2,2. Idle time beech mein. Busy = 4, T = 12
    [Fact]
    public void IdleTime_ReducesUtilization()
    {
        var r = Simulator.RunFcfs(new[] { (0.0, 2.0), (10.0, 2.0) }, 1);
        Assert.Equal(12.0, r.TotalTime, 10);
        Assert.Equal(4.0 / 12, r.Utilization, 10);
        Assert.Equal(0.0, r.AvgWaiting, 10);
        Assert.Equal(0.0, r.AvgQueueLength, 10);
    }

    // Arrivals 0,1,2; service 4,4,1; 2 servers
    // P1: S1 0-4, P2: S2 1-5, P3 queue mein 2-4 phir S1 4-5. T = 5
    // WT = 0,0,2. TA = 4,4,3. Queue area = 2 -> Lq = 2/5. Busy area = 9 -> util = 9/10
    [Fact]
    public void TwoServers_HandCalculation()
    {
        var r = Simulator.RunFcfs(new[] { (0.0, 4.0), (1.0, 4.0), (2.0, 1.0) }, 2);
        Assert.Equal(5.0, r.TotalTime, 10);
        Assert.Equal(2.0 / 3, r.AvgWaiting, 10);
        Assert.Equal(11.0 / 3, r.AvgTurnaround, 10);
        Assert.Equal(2.0 / 5, r.AvgQueueLength, 10);
        Assert.Equal(0.9, r.Utilization, 10);
        Assert.Contains(new ServiceSegment(1, 1, 0, 4), r.Segments);
        Assert.Contains(new ServiceSegment(2, 2, 1, 5), r.Segments);
        Assert.Contains(new ServiceSegment(1, 3, 4, 5), r.Segments);
    }

    // Departure aur arrival dono t=3 pe: departure pehle, to P2 ko queue nahi milti
    [Fact]
    public void Departure_Processed_Before_Arrival_AtSameTime()
    {
        var r = Simulator.RunFcfs(new[] { (0.0, 3.0), (3.0, 1.0) }, 1);
        Assert.DoesNotContain(r.QueuePoints, q => q.Length > 0);
        Assert.Equal(0.0, r.Patients[1].Waiting, 10);
    }

    [Fact]
    public void EventLog_IsChronological()
    {
        var r = Simulator.RunFcfs(new[] { (0.0, 3.0), (1.0, 2.0), (2.0, 1.0) }, 1);
        for (int i = 1; i < r.Log.Count; i++)
            Assert.True(r.Log[i].Time >= r.Log[i - 1].Time);
    }

    [Fact]
    public void FutureEventList_OrdersByTime_ThenType_ThenSequence()
    {
        var f = new FutureEventList();
        f.Schedule(5, EventType.Arrival, 1);
        f.Schedule(2, EventType.Arrival, 2);
        f.Schedule(5, EventType.Departure, 3);
        f.Schedule(2, EventType.Arrival, 4);
        Assert.Equal(2, f.Next().PatientId);
        Assert.Equal(4, f.Next().PatientId);
        Assert.Equal(3, f.Next().PatientId);
        Assert.Equal(1, f.Next().PatientId);
    }

    [Fact]
    public void EmptyInput_Throws()
        => Assert.Throws<ArgumentException>(() => Simulator.RunFcfs(new (double, double)[0], 1));

    [Fact]
    public void DecreasingArrivals_Throws()
        => Assert.Throws<ArgumentException>(
            () => Simulator.RunFcfs(new[] { (5.0, 1.0), (2.0, 1.0) }, 1));
}