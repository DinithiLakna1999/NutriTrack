using Microsoft.OpenApi;
using NutriTrack.Persistence;

const string blazorCorsPolicy = "BlazorWebAssembly";

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "NutriTrack API",
            Version = "v1"
        });
});
builder.Services.AddProblemDetails();
builder.Services.AddAuthorization();
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddHealthChecks();

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "Cors:AllowedOrigins must contain at least one allowed origin.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        blazorCorsPolicy,
        policy => policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors(blazorCorsPolicy);
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program
{
}
