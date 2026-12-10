namespace PetCareHub.AppWeb.Models;

public class MlChatRequest
{
    public string Message { get; set; } = string.Empty;
    public string? PetSpecies { get; set; }
}

public class MlSuggestedServiceDto
{
    public int ServiceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public string? ImageUrl { get; set; }
}

public class MlQuickActionDto
{
    public string Label { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public class MlChatResponse
{
    public string Reply { get; set; } = string.Empty;
    public string DetectedIntent { get; set; } = string.Empty;
    public string IntentLabel { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public List<MlSuggestedServiceDto> SuggestedServices { get; set; } = new();
    public List<MlQuickActionDto> QuickActions { get; set; } = new();
}

public class MlRecommendRequest
{
    public int? PetId { get; set; }
    public string? Species { get; set; }
    public float? WeightKg { get; set; }
    public float? AgeMonths { get; set; }
    public string? Notes { get; set; }
}

public class MlRecommendedServiceDto
{
    public int ServiceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public string? ImageUrl { get; set; }
    public double Score { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class MlRecommendResponse
{
    public string PredictedCategorySlug { get; set; } = string.Empty;
    public string PredictedCategoryName { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string Explanation { get; set; } = string.Empty;
    public List<MlRecommendedServiceDto> Recommendations { get; set; } = new();
}

public class MlSentimentRequest
{
    public string Text { get; set; } = string.Empty;
}

public class MlSentimentResponse
{
    public string Text { get; set; } = string.Empty;
    public bool IsPositive { get; set; }
    public string Sentiment { get; set; } = string.Empty;
    public double Probability { get; set; }
    public double Score { get; set; }
}

public class MlModelMetricDto
{
    public string Name { get; set; } = string.Empty;
    public string Algorithm { get; set; } = string.Empty;
    public int TrainingSamples { get; set; }
    public double Accuracy { get; set; }
    public double? MacroAccuracy { get; set; }
    public double? F1Score { get; set; }
    public string ModelFile { get; set; } = string.Empty;
}

public class MlAnalyzedReviewDto
{
    public int ReviewId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public string Sentiment { get; set; } = string.Empty;
    public bool IsPositive { get; set; }
    public double Probability { get; set; }
}

public class MlReviewSentimentSummaryDto
{
    public int TotalReviews { get; set; }
    public int PositiveCount { get; set; }
    public int NegativeCount { get; set; }
    public double PositiveRate { get; set; }
    public List<MlAnalyzedReviewDto> AnalyzedReviews { get; set; } = new();
}

public class MlStatusResponse
{
    public string Engine { get; set; } = string.Empty;
    public DateTimeOffset TrainedAt { get; set; }
    public List<MlModelMetricDto> Models { get; set; } = new();
    public MlReviewSentimentSummaryDto ReviewSentimentSummary { get; set; } = new();
}
