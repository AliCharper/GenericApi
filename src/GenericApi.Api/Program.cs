using System.Text.Json.Serialization;
using GenericApi.Api.Endpoints;
using GenericApi.Api.ErrorHandling;
using GenericApi.Application;
using GenericApi.Domain.Common;
using GenericApi.Infrastructure;

// Tooling: dump the entities for the designer instead of starting the server.
if (args is ["export-entities", var exportPath])
{
    GenericApi.Api.Tools.DesignerExport.Write(exportPath);
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Entities are discovered in the Domain assembly; everything else follows from them.
builder.Services.AddApplication(typeof(BaseEntity).Assembly);
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(); // 404/405 for unknown routes are ProblemDetails too

if (app.Environment.IsDevelopment())
    await app.Services.MigrateDatabaseAsync();

app.MapEntityEndpoints();
app.MapEndpointModules();

app.Run();
