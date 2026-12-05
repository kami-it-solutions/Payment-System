var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("18")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

var parkingDb = postgres.AddDatabase("parkingdb");

builder.AddDotnetProject("parking-api", "../../clients/parking/api/Parking.Api/Parking.Api.csproj")
    .WithReference(parkingDb)
    .WaitFor(parkingDb);

builder.Build().Run();
