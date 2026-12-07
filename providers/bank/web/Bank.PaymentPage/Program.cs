using System.Text.Encodings.Web;
using System.Text.Unicode;
using Bank.PaymentPage;
using Bank.PaymentPage.BankApi;
using Bank.PaymentPage.CardPayment;
using Bank.PaymentPage.Components;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddRazorComponents();
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Latin1Supplement, UnicodeRanges.LatinExtendedA));
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddBankApiClient();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CardFormValidator>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseSecurityHeaders();
app.UseRequestLocalization(options =>
{
    string[] cultures = ["sr-Latn"];
    options.SetDefaultCulture(cultures[0]).AddSupportedCultures(cultures).AddSupportedUICultures(cultures);
});
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>();
app.MapDefaultEndpoints();

app.Run();
