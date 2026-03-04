namespace OldProspector.Models;

public class Business
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public string City { get; set; }
    public string Phone { get; set; }
    public string Website { get; set; }
    public string Category { get; set; }
    public float Rating { get; set; }
    public int ReviewCount { get; set; }
    public string Source { get; set; }
    public float OutdatedScore { get; set; }
    public string AnalysisSummary { get; set; }
    public DateTime DiscoveredAt { get; set; }
    public DateTime LastAnalyzedAt { get; set; }
    // Navigation property — one business has many signals
    public List<TechSignal> TechSignals { get; set; } = new();
}