namespace MasSimulator.Simulation;

// Enum ki value tie-break order hai: same time pe chhoti value pehle.
public enum EventType { Departure = 0, Arrival = 1 }

public record SimEvent(double Time, EventType Type, int PatientId, int Seq);

// Future Event List: events ko (time, type, seq) ke hisaab se sorted rakhti hai.
public class FutureEventList
{
    private readonly PriorityQueue<SimEvent, (double, int, int)> _q = new();
    private int _seq;

    public int Count => _q.Count;

       public int Schedule(double time, EventType type, int patientId)
    {
        var e = new SimEvent(time, type, patientId, _seq++);
        _q.Enqueue(e, (time, (int)type, e.Seq));
        return e.Seq;
    }
    public SimEvent Next() => _q.Dequeue();
}