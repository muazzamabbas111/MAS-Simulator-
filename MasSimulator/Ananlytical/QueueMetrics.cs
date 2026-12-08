namespace MasSimulator.Analytics;

// Ek model ka result. Nullable (?) ka matlab: value na ho to null
// (jaise system unstable ho ya PDF ne formula na diya ho).
public record QueueMetrics(
    string Model,
    bool IsExact,          // true = exact formula, false = approximation
    bool IsStable,
    string? Message,
    double Lambda,
    double Mu,
    double Rho,
    double? P0,
    double? Lq,
    double? L,
    double? Wq,
    double? W,
    double? PWait);