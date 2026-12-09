using Parking.Application.Users;
using Parking.Domain.Vehicles;
using Parking.Domain.Zones;

namespace Parking.Migrator.Seeding;

internal static class SeedData
{
    private const string Currency = "RSD";
    private const short OneHour = 60;

    private const TariffDays MondayToFriday =
        TariffDays.Monday | TariffDays.Tuesday | TariffDays.Wednesday | TariffDays.Thursday | TariffDays.Friday;
    private const TariffDays EveryDay = MondayToFriday | TariffDays.Saturday | TariffDays.Sunday;

    private static readonly TimeOnly _noviSadStart = new(7, 0);
    private static readonly TimeOnly _noviSadWeekdayEnd = new(21, 0);
    private static readonly TimeOnly _noviSadSaturdayEnd = new(14, 0);
    private static readonly TimeOnly _karlovciStart = new(8, 0);
    private static readonly TimeOnly _karlovciEnd = new(20, 0);

    public static IEnumerable<Zone> CreateZones(DateTimeOffset now)
    {
        yield return new Zone
        {
            Id = new Guid("2b7e4f19-8c3a-4d56-9e01-a4f6c8d2b375"),
            Code = "ns-ekstra",
            Name = "Ekstra zona",
            Kind = ZoneKind.Zone,
            Currency = Currency,
            MinDurationMinutes = OneHour,
            MaxDurationMinutes = OneHour,
            DurationStepMinutes = OneHour,
            ExtensionAllowed = false,
            RestartCooldownMinutes = 60,
            CreatedAt = now,
            Tariffs = { NoviSadWeekdays(100m), NoviSadSaturday(100m) },
        };
        yield return new Zone
        {
            Id = new Guid("c5d19a73-2e8b-4f04-b6c7-3a9e1d58f6b2"),
            Code = "ns-crvena",
            Name = "Crvena zona",
            Kind = ZoneKind.Zone,
            Currency = Currency,
            MinDurationMinutes = OneHour,
            MaxDurationMinutes = 120,
            DurationStepMinutes = OneHour,
            ExtensionAllowed = true,
            MaxExtensions = 1,
            RestartCooldownMinutes = 30,
            CreatedAt = now,
            Tariffs = { NoviSadWeekdays(60m), NoviSadSaturday(60m) },
        };
        yield return new Zone
        {
            Id = new Guid("7f3a8e26-b49d-4c15-8a72-e60c9b14d3f8"),
            Code = "ns-plava",
            Name = "Plava zona",
            Kind = ZoneKind.Zone,
            Currency = Currency,
            MinDurationMinutes = OneHour,
            DurationStepMinutes = OneHour,
            ExtensionAllowed = true,
            CreatedAt = now,
            Tariffs = { NoviSadWeekdays(50m), NoviSadSaturday(50m) },
        };
        yield return new Zone
        {
            Id = new Guid("e84c2d5b-61f7-4a39-9b0e-5d27f3a86c41"),
            Code = "ns-bela",
            Name = "Bela zona",
            Kind = ZoneKind.Zone,
            Currency = Currency,
            MinDurationMinutes = OneHour,
            DurationStepMinutes = OneHour,
            ExtensionAllowed = true,
            DayTicketPrice = 95m,
            CreatedAt = now,
            Tariffs = { NoviSadWeekdays(30m), NoviSadSaturday(30m) },
        };
        yield return new Zone
        {
            Id = new Guid("49a6f0c8-d72e-4b83-a15f-8c3e6b29d0a7"),
            Code = "ns-spens",
            Name = "Parkiralište SPENS",
            Kind = ZoneKind.Location,
            Currency = Currency,
            MinDurationMinutes = OneHour,
            DurationStepMinutes = OneHour,
            ExtensionAllowed = true,
            DayTicketPrice = 95m,
            CreatedAt = now,
            Tariffs = { NoviSadWeekdays(50m), NoviSadSaturday(50m) },
        };
        yield return new Zone
        {
            Id = new Guid("b1d87e35-4c6a-4f92-8e3b-07a5f9c26d14"),
            Code = "sk-zona-1",
            Name = "Sremski Karlovci, I zona",
            Kind = ZoneKind.Zone,
            Currency = Currency,
            MinDurationMinutes = OneHour,
            DurationStepMinutes = OneHour,
            ExtensionAllowed = true,
            CreatedAt = now,
            Tariffs = { KarlovciEveryDay(80m) },
        };
        yield return new Zone
        {
            Id = new Guid("5c92a4e7-0f3b-4d68-b7c1-e9a36d82f05b"),
            Code = "sk-parkiraliste",
            Name = "Sremski Karlovci, parkiralište",
            Kind = ZoneKind.Location,
            Currency = Currency,
            MinDurationMinutes = OneHour,
            DurationStepMinutes = OneHour,
            ExtensionAllowed = true,
            DayTicketPrice = 300m,
            CreatedAt = now,
            Tariffs = { KarlovciEveryDay(60m) },
        };
    }

    public static IEnumerable<Vehicle> CreateVehicles(DateTimeOffset now)
    {
        yield return new Vehicle
        {
            Id = new Guid("93c1e7a5-4f28-4b6d-8e03-d5a2f71c69b8"),
            UserId = DemoUser.Id,
            Plate = "NS 123-AB",
            CreatedAt = now,
        };
        yield return new Vehicle
        {
            Id = new Guid("1f5d8b3e-a927-4c60-b4e1-6c0a39d2e785"),
            UserId = DemoUser.Id,
            Plate = "NS 456-CD",
            CreatedAt = now.AddSeconds(1),
        };
    }

    private static ZoneTariff NoviSadWeekdays(decimal pricePerHour) =>
        Tariff(MondayToFriday, _noviSadStart, _noviSadWeekdayEnd, pricePerHour);

    private static ZoneTariff NoviSadSaturday(decimal pricePerHour) =>
        Tariff(TariffDays.Saturday, _noviSadStart, _noviSadSaturdayEnd, pricePerHour);

    private static ZoneTariff KarlovciEveryDay(decimal pricePerHour) =>
        Tariff(EveryDay, _karlovciStart, _karlovciEnd, pricePerHour);

    private static ZoneTariff Tariff(TariffDays days, TimeOnly start, TimeOnly end, decimal pricePerHour) =>
        new() { DaysOfWeek = days, StartTime = start, EndTime = end, PricePerHour = pricePerHour };
}
