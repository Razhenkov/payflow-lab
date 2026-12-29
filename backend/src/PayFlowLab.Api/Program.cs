using System.Text.Json.Serialization;
using PayFlowLab.Api.Endpoints;
using PayFlowLab.Api.Extensions;
using PayFlowLab.Api.Middleware;
using PayFlowLab.Application;
using PayFlowLab.Application.Transactions;
using PayFlowLab.Infrastructure;
using PayFlowLab.Infrastructure.AcquirerSimulator;
using PayFlowLab.Infrastructure.Merchants;
using PayFlowLab.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidatedOptions<TransactionProcessingOptions>(
    TransactionProcessingOptions.SectionName, o => o.Validate());
builder.Services.AddValidatedOptions<AcquirerSimulatorOptions>(
    AcquirerSimulatorOptions.SectionName, o => o.Validate());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Local convenience only. Other environments apply migrations explicitly.
    await app.Services.ApplyDatabaseMigrationsAsync();
    await app.Services.SeedDevelopmentMerchantsAsync();

    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthEndpoints();
app.MapTransactionEndpoints();
app.MapMerchantEndpoints();

await app.RunAsync();

public partial class Program { }
