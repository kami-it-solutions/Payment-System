var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("18")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

var parkingDb = postgres.AddDatabase("parkingdb");
var pspDb = postgres.AddDatabase("pspdb");

builder.AddDotnetProject("parking-api", "../../clients/parking/api/Parking.Api/Parking.Api.csproj")
    .WithReference(parkingDb)
    .WaitFor(parkingDb);

builder.AddDotnetProject("psp-api", "../../psp/api/Psp.Api/Psp.Api.csproj")
    .WithReference(pspDb)
    .WaitFor(pspDb);

builder.Build().Run();
