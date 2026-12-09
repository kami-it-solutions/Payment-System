var builder = DistributedApplication.CreateBuilder(args);

var passwordDefault = new GenerateParameterDefault { MinLength = 32, Special = false };
var keyDefault = new GenerateParameterDefault { MinLength = 64, Special = false };

IResourceBuilder<ParameterResource> AddPassword(string name) =>
    builder.AddParameter(name, passwordDefault, secret: true, persist: true);

IResourceBuilder<ParameterResource> AddKey(string name) =>
    builder.AddParameter(name, keyDefault, secret: true, persist: true);

var parkingOwnerPassword = AddPassword("parking-owner-password");
var parkingAppPassword = AddPassword("parking-app-password");
var pspOwnerPassword = AddPassword("psp-owner-password");
var pspAppPassword = AddPassword("psp-app-password");
var bankOwnerPassword = AddPassword("bank-owner-password");
var bankAppPassword = AddPassword("bank-app-password");

var bankPanHashKey = AddKey("bank-pan-hash-key");
var bankSecurityCodeKey = AddKey("bank-security-code-key");
var bankCredentialEncryptionKey = AddKey("bank-credential-encryption-key");
var bankPaymentPageKey = AddKey("bank-payment-page-key");

var pspBankKeyId = "psp-key-1";
var pspBankSecret = AddKey("psp-bank-hmac-secret");

var pspApiKeyHashKey = AddKey("psp-api-key-hash-key");
var parkingPspKeyId = "parking-key-1";
var parkingPspKeySecret = AddKey("parking-psp-api-key");

var pspWebhookEncryptionKey = AddKey("psp-webhook-encryption-key");
var parkingWebhookKeyId = "psp-webhook-1";
var parkingWebhookSecret = AddKey("psp-parking-webhook-secret");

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

var parkingMigrator = builder.AddDotnetProject("parking-migrator", "../../clients/parking/api/Parking.Migrator/Parking.Migrator.csproj")
    .WithReference(builder.AddConnectionString("parkingdb-owner", PostgresLogin("parkingdb", "parking_owner", parkingOwnerPassword)), "parkingdb")
    .WithEnvironment("Seed__Enabled", "true")
    .WaitFor(parkingDb);

var parkingApi = builder.AddDotnetProject("parking-api", "../../clients/parking/api/Parking.Api/Parking.Api.csproj")
    .WithReference(builder.AddConnectionString("parkingdb-app", PostgresLogin("parkingdb", "parking_app", parkingAppPassword)), "parkingdb")
    .WaitFor(parkingDb)
    .WaitForCompletion(parkingMigrator);

var parkingWeb = builder.AddViteApp("parking-web", "../../clients/parking/web")
    .WithPnpm()
    .WithEndpoint("http", endpoint =>
    {
        endpoint.UriScheme = "https";
        endpoint.Port = 7110;
        endpoint.TargetPort = 7110;
        endpoint.IsProxied = false;
    })
    .WithReference(parkingApi)
    .WaitFor(parkingApi);

var pspMigrator = builder.AddDotnetProject("psp-migrator", "../../psp/api/Psp.Migrator/Psp.Migrator.csproj")
    .WithReference(builder.AddConnectionString("pspdb-owner", PostgresLogin("pspdb", "psp_owner", pspOwnerPassword)), "pspdb")
    .WithEnvironment("ApiKeys__HashKey", pspApiKeyHashKey)
    .WithEnvironment("Seed__Enabled", "true")
    .WithEnvironment("Seed__ParkingBaseUrl", parkingWeb.GetEndpoint("http"))
    .WithEnvironment("Seed__ParkingKeyId", parkingPspKeyId)
    .WithEnvironment("Seed__ParkingKeySecret", parkingPspKeySecret)
    .WithEnvironment("Webhooks__EncryptionKey", pspWebhookEncryptionKey)
    .WithEnvironment("Seed__ParkingApiBaseUrl", parkingApi.GetEndpoint("https"))
    .WithEnvironment("Seed__ParkingWebhookKeyId", parkingWebhookKeyId)
    .WithEnvironment("Seed__ParkingWebhookSecret", parkingWebhookSecret)
    .WaitFor(pspDb);

var pspApi = builder.AddDotnetProject("psp-api", "../../psp/api/Psp.Api/Psp.Api.csproj")
    .WithReference(builder.AddConnectionString("pspdb-app", PostgresLogin("pspdb", "psp_app", pspAppPassword)), "pspdb")
    .WithEnvironment("ApiKeys__HashKey", pspApiKeyHashKey)
    .WithEnvironment("Card__KeyId", pspBankKeyId)
    .WithEnvironment("Card__Secret", pspBankSecret)
    .WithEnvironment("Webhooks__EncryptionKey", pspWebhookEncryptionKey)
    .WaitFor(pspDb)
    .WaitForCompletion(pspMigrator);

var pspCheckout = builder.AddViteApp("psp-checkout", "../../psp/web/apps/checkout")
    .WithPnpm()
    .WithEndpoint("http", endpoint =>
    {
        endpoint.UriScheme = "https";
        endpoint.Port = 7210;
        endpoint.TargetPort = 7210;
        endpoint.IsProxied = false;
    })
    .WithReference(pspApi)
    .WaitFor(pspApi);

pspApi.WithEnvironment("Checkout__BaseUrl", pspCheckout.GetEndpoint("http"));

parkingApi
    .WithReference(pspApi)
    .WithEnvironment("Psp__ApiKey", ReferenceExpression.Create($"psp_{parkingPspKeyId}_{parkingPspKeySecret}"))
    .WithEnvironment("PspWebhook__KeyId", parkingWebhookKeyId)
    .WithEnvironment("PspWebhook__Secret", parkingWebhookSecret);

var bankMigrator = builder.AddDotnetProject("bank-migrator", "../../providers/bank/api/Bank.Migrator/Bank.Migrator.csproj")
    .WithReference(builder.AddConnectionString("bankdb-owner", PostgresLogin("bankdb", "bank_owner", bankOwnerPassword)), "bankdb")
    .WithEnvironment("Issuing__PanHashKey", bankPanHashKey)
    .WithEnvironment("Issuing__SecurityCodeKey", bankSecurityCodeKey)
    .WithEnvironment("Acquiring__CredentialEncryptionKey", bankCredentialEncryptionKey)
    .WithEnvironment("Seed__Enabled", "true")
    .WithEnvironment("Seed__PspBaseUrl", pspApi.GetEndpoint("https"))
    .WithEnvironment("Seed__PspKeyId", pspBankKeyId)
    .WithEnvironment("Seed__PspSecret", pspBankSecret)
    .WaitFor(bankDb);

builder.AddDotnetProject("bank-test-cards", "../../providers/bank/api/Bank.Migrator/Bank.Migrator.csproj")
    .WithArgs("print-test-cards")
    .WithEnvironment("Issuing__PanHashKey", bankPanHashKey)
    .WithEnvironment("Issuing__SecurityCodeKey", bankSecurityCodeKey)
    .WithExplicitStart();

var bankApi = builder.AddDotnetProject("bank-api", "../../providers/bank/api/Bank.Api/Bank.Api.csproj")
    .WithReference(builder.AddConnectionString("bankdb-app", PostgresLogin("bankdb", "bank_app", bankAppPassword)), "bankdb")
    .WithEnvironment("Issuing__PanHashKey", bankPanHashKey)
    .WithEnvironment("Issuing__SecurityCodeKey", bankSecurityCodeKey)
    .WithEnvironment("Acquiring__CredentialEncryptionKey", bankCredentialEncryptionKey)
    .WithEnvironment("PaymentPage__ServiceKey", bankPaymentPageKey)
    .WaitFor(bankDb)
    .WaitForCompletion(bankMigrator);

var bankPaymentPage = builder.AddDotnetProject("bank-payment-page", "../../providers/bank/web/Bank.PaymentPage/Bank.PaymentPage.csproj")
    .WithReference(bankApi)
    .WithEnvironment("BankApi__ServiceKey", bankPaymentPageKey)
    .WaitFor(bankApi);

bankApi.WithEnvironment("PaymentPage__BaseUrl", bankPaymentPage.GetEndpoint("https"));
pspApi.WithReference(bankApi);

builder.Build().Run();
