namespace WBCardGuru.Bot.Models;

public class MarketAnalysis
{
    public string SearchQuery { get; set; } = string.Empty;
    public DateTime AnalysisDate { get; set; } = DateTime.Now;
    public List<ProductData> Products { get; set; } = new();
    public List<ProductReviews> Reviews { get; set; } = new();
    
    // Статистика по ценам
    public PriceAnalysis PriceAnalysis { get; set; } = new();
    
    // Анализ отзывов
    public ReviewAnalysis ReviewAnalysis { get; set; } = new();
    
    // Общие выводы
    public List<string> Strengths { get; set; } = new();
    public List<string> Weaknesses { get; set; } = new();
    public List<string> Opportunities { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    public string MarketForecast { get; set; } = string.Empty;
    
    // Сырой ответ от AI
    public string RawResponse { get; set; } = string.Empty;
}

public class PriceAnalysis
{
    public double WildberriesAveragePrice { get; set; }
    public double OzonAveragePrice { get; set; }
    public double OverallAveragePrice { get; set; }
    public double MinPrice { get; set; }
    public double MaxPrice { get; set; }
    public List<string> PriceSegments { get; set; } = new();
}

public class ReviewAnalysis
{
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public List<string> CommonPositiveKeywords { get; set; } = new();
    public List<string> CommonNegativeKeywords { get; set; } = new();
    public List<string> FrequentComplaints { get; set; } = new();
    public List<string> FrequentPraises { get; set; } = new();
} 