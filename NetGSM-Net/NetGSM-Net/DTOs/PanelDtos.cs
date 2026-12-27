namespace NetGSM.Panel.DTOs;

public sealed record HealthStatusDto(string Status, string? Database, DateTimeOffset Utc);
