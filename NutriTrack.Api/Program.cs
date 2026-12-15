var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Every business endpoint joins this single /v1 group (docs/v1-spa-api-contract-design-note.md).
// /healthz (Story #15) is the only sanctioned route outside it.
var v1 = app.MapGroup("/v1");

// Static body only: no I/O, configuration, build or environment data (Story 63, NFR1 and NFR2).
v1.MapGet("/ping", () => Results.Ok(new { status = "ok", version = "v1" }));

app.Run();
