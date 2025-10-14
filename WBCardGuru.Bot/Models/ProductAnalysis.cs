namespace WBCardGuru.Bot.Models;

public class ProductAnalysis
{
    public string RawResponse { get; set; } = string.Empty;
    public List<string> Strengths { get; set; } = new();
    public List<string> Improvements { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    public string Forecast { get; set; } = string.Empty;
} 