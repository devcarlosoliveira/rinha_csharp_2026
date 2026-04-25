using System.Collections.Frozen;
using Api;

// Startup bloqueante — /ready só existe depois que tudo carregou (ADR-010)
var norm = Loader.LoadNorm("resources/normalization.json");
var mcc  = Loader.LoadMcc("resources/mcc_risk.json");
var db   = Loader.LoadRefs("resources/references.json.gz");

if (System.Numerics.Vector<float>.Count < 4)
    throw new PlatformNotSupportedException(
        $"Requer SIMD mínimo de 128-bit; detectado: Vector<float>.Count={System.Numerics.Vector<float>.Count}");

var builder = WebApplication.CreateSlimBuilder(args);

builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxConcurrentConnections        = 2048;
    k.Limits.MinRequestBodyDataRate           = null;
    k.Limits.MinResponseDataRate              = null;
    k.Limits.KeepAliveTimeout                 = TimeSpan.FromSeconds(120);
    k.ListenAnyIP(8080, o => o.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
});

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));

var app = builder.Build();

app.MapGet("/ready", () => Results.Ok());
app.MapPost("/fraud-score", (HttpContext ctx) => Handlers.FraudScore(ctx, db, norm, mcc));

app.Run();
