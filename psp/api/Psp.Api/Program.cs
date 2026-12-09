using Psp.Api.Authentication;
using Psp.Api.Bank;
using Psp.Api.Checkout;
using Psp.Api.Transactions;
using Psp.Application;
using Psp.Infrastructure;
using Psp.PaymentMethods.Card;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();
builder.Services.AddWebhookDelivery();
builder.Services.AddApplication();
builder.Services.AddCardPayments();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddMerchantAuthentication();
builder.Services.AddBankAuthentication();
builder.Services.AddOptions<CheckoutOptions>()
    .BindConfiguration(CheckoutOptions.SectionName)
    .Validate(o => o.BaseUrl is { IsAbsoluteUri: true }, "Checkout:BaseUrl is missing or not absolute.")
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
app.MapGroup("/api/merchant")
    .RequireAuthorization(MerchantAuthentication.PolicyName)
    .MapTransactionEndpoints();
app.MapGroup("/api/checkout")
    .MapCheckoutEndpoints();
app.MapGroup("/api/bank")
    .RequireAuthorization(BankAuthentication.PolicyName)
    .MapBankCallbackEndpoints();
app.MapGroup("/bank")
    .MapBankReturnEndpoints();

app.Run();
