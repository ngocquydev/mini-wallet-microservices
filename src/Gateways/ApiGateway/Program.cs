using Shared.Observability;

var builder = WebApplication.CreateBuilder(args);

builder.AddSharedObservability("ApiGateway");

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseSharedObservability();
app.MapReverseProxy();

app.Run();