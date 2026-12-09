using Parking.Domain.Zones;

namespace Parking.Application.Zones.ListZones;

public sealed record ZoneSummary(Guid Id, string Name, ZoneKind Kind, string Currency);
