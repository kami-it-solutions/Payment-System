var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("18")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

var parkingDb = postgres.AddDatabase("parkingdb");
var pspDb = postgres.AddDatabase("pspdb");
var bankDb = postgres.AddDatabase("bankdb");

builder.AddDotnetProject("parking-api", "../../clients/parking/api/Parking.Api/Parking.Api.csproj")
    .WithReference(parkingDb)
    .WaitFor(parkingDb);

builder.AddDotnetProject("psp-api", "../../psp/api/Psp.Api/Psp.Api.csproj")
    .WithReference(pspDb)
    .WaitFor(pspDb);

var bankApi = builder.AddDotnetProject("bank-api", "../../providers/bank/api/Bank.Api/Bank.Api.csproj")
    .WithReference(bankDb)
    .WaitFor(bankDb);

builder.AddDotnetProject("bank-payment-page", "../../providers/bank/web/Bank.PaymentPage/Bank.PaymentPage.csproj")
    .WithReference(bankApi)
    .WaitFor(bankApi);

builder.Build().Run();
