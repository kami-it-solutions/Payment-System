var builder = DistributedApplication.CreateBuilder(args);

var passwordDefault = new GenerateParameterDefault { MinLength = 32, Special = false };

IResourceBuilder<ParameterResource> AddPassword(string name) =>
    builder.AddParameter(name, passwordDefault, secret: true, persist: true);

var parkingOwnerPassword = AddPassword("parking-owner-password");
var parkingAppPassword = AddPassword("parking-app-password");
var pspOwnerPassword = AddPassword("psp-owner-password");
var pspAppPassword = AddPassword("psp-app-password");
var bankOwnerPassword = AddPassword("bank-owner-password");
var bankAppPassword = AddPassword("bank-app-password");

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("18")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent)
    .WithInitFiles("../../deploy/postgres/init")
    .WithEnvironment("PARKING_OWNER_PASSWORD", parkingOwnerPassword)
    .WithEnvironment("PARKING_APP_PASSWORD", parkingAppPassword)
    .WithEnvironment("PSP_OWNER_PASSWORD", pspOwnerPassword)
    .WithEnvironment("PSP_APP_PASSWORD", pspAppPassword)
    .WithEnvironment("BANK_OWNER_PASSWORD", bankOwnerPassword)
    .WithEnvironment("BANK_APP_PASSWORD", bankAppPassword);

ReferenceExpression PostgresLogin(
    string database, string user, IResourceBuilder<ParameterResource> password)
{
    var endpoint = postgres.Resource.PrimaryEndpoint;
    return ReferenceExpression.Create(
        $"Host={endpoint.Property(EndpointProperty.Host)};Port={endpoint.Property(EndpointProperty.Port)};Username={user};Password={password};Database={database}");
}

var parkingDb = postgres.AddDatabase("parkingdb");
var pspDb = postgres.AddDatabase("pspdb");
var bankDb = postgres.AddDatabase("bankdb");

builder.AddDotnetProject("parking-api", "../../clients/parking/api/Parking.Api/Parking.Api.csproj")
    .WithReference(parkingDb)
    .WaitFor(parkingDb);

builder.AddDotnetProject("psp-api", "../../psp/api/Psp.Api/Psp.Api.csproj")
    .WithReference(pspDb)
    .WaitFor(pspDb);

var bankMigrator = builder.AddDotnetProject("bank-migrator", "../../providers/bank/api/Bank.Migrator/Bank.Migrator.csproj")
    .WithReference(builder.AddConnectionString("bankdb-owner", PostgresLogin("bankdb", "bank_owner", bankOwnerPassword)), "bankdb")
    .WaitFor(bankDb);

var bankApi = builder.AddDotnetProject("bank-api", "../../providers/bank/api/Bank.Api/Bank.Api.csproj")
    .WithReference(builder.AddConnectionString("bankdb-app", PostgresLogin("bankdb", "bank_app", bankAppPassword)), "bankdb")
    .WaitFor(bankDb)
    .WaitForCompletion(bankMigrator);

builder.AddDotnetProject("bank-payment-page", "../../providers/bank/web/Bank.PaymentPage/Bank.PaymentPage.csproj")
    .WithReference(bankApi)
    .WaitFor(bankApi);

builder.Build().Run();
