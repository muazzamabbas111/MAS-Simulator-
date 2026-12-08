namespace MasSimulator.Simulation;

public enum PriorityMode { None, NonPreemptive, Preemptive }

public static class Simulator
{
    // Bina priority (FCFS)
    public static SimulationResult RunFcfs(
        IReadOnlyList<(double Arrival, double Service)> input, int servers)
        => Run(input.Select(x => (Arrival: x.Arrival, Service: x.Service, Priority: 1)).ToList(),
               servers, PriorityMode.None);

    public static SimulationResult Run(
        IReadOnlyList<(double Arrival, double Service, int Priority)> input,
        int servers, PriorityMode mode)
    {
        if (input.Count == 0) throw new ArgumentException("No patients.");
        if (servers < 1) throw new ArgumentException("servers must be at least 1.");

        var patients = new List<Patient>();
        double prev = 0;
        for (int i = 0; i < input.Count; i++)
        {
            var (a, s, pr) = input[i];
            if (a < prev) throw new ArgumentException("Arrival times must not decrease.");
            if (s <= 0) throw new ArgumentException("Service time must be positive.");
            if (pr < 1) throw new ArgumentException("Priority must be 1 or greater.");
            patients.Add(new Patient(i + 1, a, s, pr) { Interarrival = a - prev });
            prev = a;
        }

        var fel = new FutureEventList();

        // Wait queue: (priority, original arrival, id) chhota pehle.
        // Mode None mein priority 0 sab ke liye = pure FIFO.
        var queue = new PriorityQueue<Patient, (int, double, int)>();
        (int, double, int) Key(Patient p) =>
            (mode == PriorityMode.None ? 0 : p.Priority, p.Arrival, p.Id);

        var running = new Patient?[servers];
        var segStart = new double[servers];
        var curDep = new int[patients.Count + 1];   // har patient ka valid Departure event (Seq)
        Array.Fill(curDep, -1);

        var segments = new List<ServiceSegment>();
        var log = new List<EventLogEntry>();
        var queuePoints = new List<(double Time, int Length)> { (0.0, 0) };
        int busy = 0;
        double lastT = 0, queueArea = 0, busyArea = 0;

        // Time-weighted areas (PDF p.7): state badalne se PEHLE area jodo.
        void Advance(double t)
        {
            queueArea += queue.Count * (t - lastT);
            busyArea += busy * (t - lastT);
            lastT = t;
        }

        void StartService(Patient p, int s, double t)
        {
            bool first = p.FirstStart == null;
            if (first) p.FirstStart = t;
            p.Server = s + 1;
            running[s] = p;
            segStart[s] = t;
            busy++;
            log.Add(new EventLogEntry(t, first ? "ServiceStart" : "ServiceResume", p.Id, s + 1));
            curDep[p.Id] = fel.Schedule(t + p.Remaining, EventType.Departure, p.Id);
        }

        fel.Schedule(patients[0].Arrival, EventType.Arrival, 1);

        while (fel.Count > 0)
        {
            var e = fel.Next();
            // Purana (stale) departure: patient ko rok diya gaya tha. Clock bhi aage nahi badhani.
            if (e.Type == EventType.Departure && curDep[e.PatientId] != e.Seq) continue;

            Advance(e.Time);
            double now = e.Time;
            var p = patients[e.PatientId - 1];

            if (e.Type == EventType.Arrival)
            {
                log.Add(new EventLogEntry(now, "Arrival", p.Id, null));
                if (e.PatientId < patients.Count)   // agla arrival schedule karo
                    fel.Schedule(patients[e.PatientId].Arrival, EventType.Arrival, e.PatientId + 1);

                int idle = Array.FindIndex(running, x => x == null);   // server 1 pehle
                if (idle >= 0)
                {
                    StartService(p, idle, now);
                    continue;
                }

                // Saare servers busy: preemptive mode mein kisi ko rok sakte hain?
                int v = -1;
                if (mode == PriorityMode.Preemptive)
                {
                    for (int s = 0; s < servers; s++)
                        if (running[s]!.Priority > p.Priority &&
                            (v < 0 || running[s]!.Priority >= running[v]!.Priority))
                            v = s;   // sabse bada priority number; barabar mein bada server number
                }

                if (v >= 0)
                {
                    var victim = running[v]!;
                    double done = now - segStart[v];
                    if (done > 0)
                        segments.Add(new ServiceSegment(v + 1, victim.Id, segStart[v], now, true));
                    victim.Remaining -= done;            // remaining service time save
                    victim.Interruptions++;
                    curDep[victim.Id] = -1;              // uska purana departure ab invalid
                    log.Add(new EventLogEntry(now, "ServiceInterrupt", victim.Id, v + 1));
                    running[v] = null;
                    busy--;
                    queue.Enqueue(victim, Key(victim));
                    queuePoints.Add((now, queue.Count));
                    StartService(p, v, now);
                }
                else
                {
                    queue.Enqueue(p, Key(p));
                    queuePoints.Add((now, queue.Count));
                }
            }
            else // Departure
            {
                int s = Array.IndexOf(running, p);
                p.End = now;
                p.Remaining = 0;
                segments.Add(new ServiceSegment(s + 1, p.Id, segStart[s], now));
                log.Add(new EventLogEntry(now, "Departure", p.Id, s + 1));
                running[s] = null;
                busy--;
                if (queue.Count > 0)
                {
                    var next = queue.Dequeue();
                    queuePoints.Add((now, queue.Count));
                    StartService(next, s, now);
                }
            }
        }

        double total = lastT;
        return new SimulationResult(
            patients, segments, log, queuePoints, total,
            patients.Average(x => x.Waiting),
            patients.Average(x => x.Turnaround),
            patients.Average(x => x.Response),
            queueArea / total,
            busyArea / (servers * total));
    }
}