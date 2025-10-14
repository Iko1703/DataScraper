namespace WBCardGuru.Bot.Models;

public class ReviewData
{
    public string Text { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Author { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Platform { get; set; } = string.Empty; // "Wildberries" или "Ozon"
}

public class ProductReviews
{
    public string ProductUrl { get; set; } = string.Empty;
    public string ProductTitle { get; set; } = string.Empty;
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public List<ReviewData> Reviews { get; set; } = new();
    public string Platform { get; set; } = string.Empty;
} 