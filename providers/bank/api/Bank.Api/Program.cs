using Bank.Api.Acquiring;
using Bank.Api.Authentication;
using Bank.Application;
using Bank.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();
builder.Services.AddApplication();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddPspAuthentication();
builder.Services.AddOptions<PaymentPageOptions>()
    .BindConfiguration(PaymentPageOptions.SectionName)
    .Validate(o => o.BaseUrl is { IsAbsoluteUri: true }, "PaymentPage:BaseUrl is missing or not absolute.")
    .ValidateOnStart();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapGroup("/api/psp")
    .RequireAuthorization(PspAuthentication.PolicyName)
    .MapPaymentRequestEndpoints();

app.Run();
