namespace MasSimulator.Simulation;

public record ServiceSegment(int Server, int PatientId, double Start, double End, bool Interrupted = false);

public record EventLogEntry(double Time, string Type, int PatientId, int? Server);

public record SimulationResult(
    List<Patient> Patients,
    List<ServiceSegment> Segments,                  // Gantt ka data
    List<EventLogEntry> Log,
    List<(double Time, int Length)> QueuePoints,    // queue length graph ka data
    double TotalTime,
    double AvgWaiting,
    double AvgTurnaround,
    double AvgResponse,
    double AvgQueueLength,
    double Utilization);