using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.DTOs;

public class MlChatRequest
{
    [Required(ErrorMessage = "Vui lòng nhập nội dung câu hỏi.")]
    [MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? PetSpecies { get; set; }
}

public class MlSuggestedServiceDto
{
    public int ServiceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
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
    public IReadOnlyList<MlSuggestedServiceDto> SuggestedServices { get; set; } = Array.Empty<MlSuggestedServiceDto>();
    public IReadOnlyList<MlQuickActionDto> QuickActions { get; set; } = Array.Empty<MlQuickActionDto>();
}

public class MlRecommendRequest
{
    public int? PetId { get; set; }

    [MaxLength(50)]
    public string? Species { get; set; }

    [Range(0.1, 200)]
    public float? WeightKg { get; set; }

    [Range(0, 360)]
    public float? AgeMonths { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}

public class MlServiceRecommendationDto
{
    public int ServiceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public double Score { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class MlRecommendResponse
{
    public string PredictedCategorySlug { get; set; } = string.Empty;
    public string PredictedCategoryName { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string Explanation { get; set; } = string.Empty;
    public IReadOnlyList<MlServiceRecommendationDto> Recommendations { get; set; } = Array.Empty<MlServiceRecommendationDto>();
}

public class MlSentimentRequest
{
    [Required(ErrorMessage = "Vui lòng nhập nội dung cần phân tích.")]
    [MaxLength(1000)]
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
    public string Comment { get; set; } = string.Empty;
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
    public IReadOnlyList<MlAnalyzedReviewDto> AnalyzedReviews { get; set; } = Array.Empty<MlAnalyzedReviewDto>();
}

public class MlStatusResponse
{
    public string Engine { get; set; } = string.Empty;
    public DateTimeOffset TrainedAt { get; set; }
    public IReadOnlyList<MlModelMetricDto> Models { get; set; } = Array.Empty<MlModelMetricDto>();
    public MlReviewSentimentSummaryDto ReviewSentimentSummary { get; set; } = new();
}
