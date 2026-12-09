using Bank.Api.Acquiring;
using Bank.Api.Authentication;
using Bank.Api.PaymentPage;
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
builder.Services.AddPaymentPageAuthentication();
builder.Services.AddPspResultNotifier();
builder.Services.AddOptions<PaymentPageOptions>()
    .BindConfiguration(PaymentPageOptions.SectionName)
    .Validate(o => o.BaseUrl is { IsAbsoluteUri: true }, "PaymentPage:BaseUrl is missing or not absolute.")
    .Validate(
        o => o.ServiceKey.Length >= PaymentPageOptions.MinimumServiceKeyLength,
        "PaymentPage:ServiceKey is missing or too short.")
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
app.MapGroup("/api/payment-page")
    .RequireAuthorization(PaymentPageAuthentication.PolicyName)
    .MapPaymentPageEndpoints();

app.Run();
