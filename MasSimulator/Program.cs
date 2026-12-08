using MasSimulator.Api;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();   // index.html ko default page banata hai
app.UseStaticFiles();    // wwwroot ki files serve karta hai

app.MapGet("/api/health", () => new { status = "ok", app = "MAS Simulator" });

app.MapPost("/api/simulate", (SimulationRequest req) =>
{
    try { return Results.Ok(SimulationService.Run(req)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapPost("/api/analytical", (AnalyticalRequest req) =>
{
    try { return Results.Ok(AnalyticalService.Calculate(req)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.Run();