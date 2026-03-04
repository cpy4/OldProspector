namespace OldProspector.Models;

public class TechSignal
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Category { get; set; }
    public Severity Severity { get; set; }
    public int BusinessId { get; set; }
    public Business Business { get; set; }
}

public enum Severity {
    Low, Medium, High
}