using MasSimulator.Analytics;

namespace MasSimulator.Api;

// Kind: "exponential" (P1 = mean), "uniform" (P1 = min, P2 = max), "deterministic" (P1 = value)
public record DistributionDto(string Kind, double P1, double P2 = 0);

// Priority: "none", "nonpreemptive", "preemptive". LCG fields optional hain.
public record SimulationRequest(
    int Servers, int Patients, DistributionDto Arrival, DistributionDto Service,
    string? Priority, double UrgentProbability, long Seed,
    long? LcgA, long? LcgB, long? LcgM,
    int? PriorityMin = null, int? PriorityMax = null,
    long? PriLcgA = null, long? PriLcgB = null, long? PriLcgM = null, long? PrioritySeed = null);

public record MetricsDto(int Patients, int Servers, double TotalTime, double AvgWaiting,
    double AvgTurnaround, double AvgResponse, double AvgQueueLength, double Utilization);

public record PriorityStatDto(int Priority, int Count, double AvgWaiting, double AvgTurnaround);

public record PatientDto(int Id, int Priority, double Interarrival, double Arrival, double Service,
    double FirstStart, double End, int Server, int Interruptions,
    double Waiting, double Turnaround, double Response);

public record SegmentDto(int Server, int PatientId, double Start, double End,
    double Duration, bool Interrupted);

public record LogDto(double Time, string Type, int PatientId, int? Server);

public record PointDto(double X, double Y);

public record GraphsDto(List<PointDto> AvgWaitingVsTime, List<PointDto> CumulativeArrivals,
    List<PointDto> AvgTurnaroundVsTime, List<PointDto> QueueLength);

public record SimulationResponse(
    string Model, string Discipline, MetricsDto Metrics, List<PriorityStatDto> ByPriority,
    QueueMetrics? Theory, GraphsDto Graphs, List<SegmentDto> Segments,
    List<PatientDto> Patients, List<LogDto> Log, List<string> Notes);