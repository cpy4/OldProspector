namespace OldProspector.Models;

public class ProspectingConfig
{
    public string YelpApiKey { get; set; } = "";
    public string GoogleApiKey { get; set; } = "";
    public double Latitude { get; set; } = 32.7767;
    public double Longitude { get; set; } = -96.7970;
    public int RadiusMeters { get; set; } = 40000;
    public int RequestDelayMs { get; set; } = 500;
    public int MaxConcurrentRequests { get; set; } = 3;
    public List<string> Categories { get; set; } = new();
}