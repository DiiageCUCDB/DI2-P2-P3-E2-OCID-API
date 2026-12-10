namespace OCID.Redis.Configuration;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public bool Enabled { get; set; } = true;

    public string Store { get; set; } = "Memory";

    public int TokenLimit { get; set; } = 100;

    public int TokensPerPeriod { get; set; } = 100;

    public int ReplenishmentPeriodSeconds { get; set; } = 60;
}