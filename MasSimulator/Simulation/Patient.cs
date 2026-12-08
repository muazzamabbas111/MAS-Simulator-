namespace MasSimulator.Simulation;

public class Patient
{
    public Patient(int id, double arrival, double service, int priority = 1)
    {
        Id = id; Arrival = arrival; Service = service;
        Priority = priority; Remaining = service;
    }

    public int Id { get; }
    public double Arrival { get; }            // A_i
    public double Service { get; }            // S_i, total required service
    public int Priority { get; }              // chhota number = zyada urgent
    public double Remaining { get; set; }     // preemption ke liye bacha hua service time
    public int Interruptions { get; set; }
    public double Interarrival { get; set; }  // IA_i = A_i - A_(i-1)
    public double? FirstStart { get; set; }   // ST_i
    public double? End { get; set; }          // End_i
    public int? Server { get; set; }          // aakhri server jahan service hui (1-based)

    // PDF p.6: TA = End - A, WT = TA - S, RT = ST - A
    public double Turnaround => End!.Value - Arrival;
    public double Waiting => Turnaround - Service;
    public double Response => FirstStart!.Value - Arrival;
}