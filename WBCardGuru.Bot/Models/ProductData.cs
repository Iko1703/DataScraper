namespace WBCardGuru.Bot.Models;

public class ProductData
{
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Price { get; set; } = string.Empty;
    public string Rating { get; set; } = string.Empty;
    public string ReviewsCount { get; set; } = string.Empty;
    public List<string> Images { get; set; } = new();
    public Dictionary<string, string> Characteristics { get; set; } = new();
} 