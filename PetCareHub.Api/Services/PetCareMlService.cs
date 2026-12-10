using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Data;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;

namespace PetCareHub.Api.Services;

public sealed partial class PetCareMlService
{
    public const string EngineVersion = "ML.NET (Microsoft.ML 5.0.1 - C#)";

    private static readonly string[] ValidCategorySlugs =
    [
        "tam-grooming",
        "kham-dieu-tri-thu-y",
        "tiem-phong-xet-nghiem",
        "khach-san-thu-cung",
        "spa-huan-luyen"
    ];

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<PetCareMlService> _logger;
    private readonly MLContext _mlContext;
    private readonly object _syncLock = new();

    private bool _initialized;
    private DateTimeOffset _trainedAt;
    private List<MlModelMetricDto> _modelMetrics = new();

    private PredictionEngine<ChatIntentInput, ChatIntentPrediction>? _chatEngine;
    private PredictionEngine<ServiceRecommendInput, ServiceRecommendPrediction>? _recommendEngine;
    private PredictionEngine<SentimentInput, SentimentPrediction>? _sentimentEngine;

    public PetCareMlService(
        IServiceScopeFactory scopeFactory,
        IWebHostEnvironment env,
        ILogger<PetCareMlService> logger)
    {
        _scopeFactory = scopeFactory;
        _env = env;
        _logger = logger;
        _mlContext = new MLContext(seed: 42);
    }

    public void EnsureInitialized()
    {
        if (_initialized)
        {
            return;
        }

        lock (_syncLock)
        {
            if (_initialized)
            {
                return;
            }

            TrainAllModelsInternal();
            _initialized = true;
        }
    }

    public MlStatusResponse Retrain(PetCareDbContext db)
    {
        lock (_syncLock)
        {
            TrainAllModelsInternal();
            _initialized = true;
            return BuildStatusInternal(db);
        }
    }

    public MlStatusResponse GetStatus(PetCareDbContext db)
    {
        EnsureInitialized();
        lock (_syncLock)
        {
            return BuildStatusInternal(db);
        }
    }

    public (string Intent, double Confidence, Dictionary<string, double> AllScores) PredictChatIntent(
        string message,
        string? petSpecies = null)
    {
        EnsureInitialized();
        var combined = string.IsNullOrWhiteSpace(petSpecies)
            ? message
            : $"{message} {petSpecies}";

        var input = new ChatIntentInput
        {
            NormalizedText = NormalizeVietnamese(combined)
        };

        lock (_syncLock)
        {
            var prediction = _chatEngine!.Predict(input);
            var scores = ExtractClassScores(_chatEngine.OutputSchema, prediction.Score, prediction.PredictedIntent);
            var confidence = scores.TryGetValue(prediction.PredictedIntent, out var conf)
                ? conf
                : (prediction.Score is { Length: > 0 } ? prediction.Score.Max() : 0.75);

            return (prediction.PredictedIntent, Math.Round(Math.Clamp(confidence, 0.0, 1.0), 4), scores);
        }
    }

    public (string CategorySlug, double Confidence, Dictionary<string, double> CategoryScores) PredictServiceCategory(
        string? species,
        float weightKg,
        float ageMonths,
        string? notes)
    {
        EnsureInitialized();
        var input = new ServiceRecommendInput
        {
            Species = NormalizeSpecies(species),
            WeightKg = Math.Clamp(weightKg, 0.2f, 120f),
            AgeMonths = Math.Clamp(ageMonths, 0f, 300f),
            NormalizedNotes = NormalizeVietnamese(string.IsNullOrWhiteSpace(notes) ? "cham soc thu cung dinh ky" : notes)
        };

        lock (_syncLock)
        {
            var prediction = _recommendEngine!.Predict(input);
            var scores = ExtractClassScores(_recommendEngine.OutputSchema, prediction.Score, prediction.PredictedCategorySlug);
            var confidence = scores.TryGetValue(prediction.PredictedCategorySlug, out var conf)
                ? conf
                : (prediction.Score is { Length: > 0 } ? prediction.Score.Max() : 0.70);

            return (prediction.PredictedCategorySlug, Math.Round(Math.Clamp(confidence, 0.0, 1.0), 4), scores);
        }
    }

    public MlSentimentResponse PredictSentiment(string text)
    {
        EnsureInitialized();
        var input = new SentimentInput
        {
            NormalizedText = NormalizeVietnamese(text)
        };

        lock (_syncLock)
        {
            var prediction = _sentimentEngine!.Predict(input);
            var prob = GuardMetric(prediction.Probability);
            var score = GuardMetric(prediction.Score);
            var isPositive = prediction.PredictedLabel;

            return new MlSentimentResponse
            {
                Text = text,
                IsPositive = isPositive,
                Sentiment = isPositive ? "Tích cực" : "Tiêu cực",
                Probability = Math.Round(Math.Clamp(prob, 0.0, 1.0), 4),
                Score = Math.Round(score, 4)
            };
        }
    }

    public static string NormalizeVietnamese(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var lower = MultiSpaceRegex().Replace(text.Trim().ToLowerInvariant(), " ");
        var decomposed = lower.Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);

        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        var ascii = MultiSpaceRegex().Replace(sb.ToString().Normalize(NormalizationForm.FormC), " ").Trim();
        return string.Equals(lower, ascii, StringComparison.Ordinal)
            ? lower
            : $"{lower} {ascii}";
    }

    public static string NormalizeSpecies(string? species)
    {
        if (string.IsNullOrWhiteSpace(species))
        {
            return "All";
        }

        var ascii = NormalizeVietnamese(species);
        if (ascii.Contains("meo") || ascii.Contains("cat"))
        {
            return "Cat";
        }

        if (ascii.Contains("cho") || ascii.Contains("dog") || ascii.Contains("cun"))
        {
            return "Dog";
        }

        return "All";
    }

    private MlStatusResponse BuildStatusInternal(PetCareDbContext db)
    {
        var reviews = db.Reviews
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Service)
            .OrderByDescending(r => r.CreatedAt)
            .ToList();

        var analyzed = new List<MlAnalyzedReviewDto>(reviews.Count);
        foreach (var r in reviews)
        {
            var comment = string.IsNullOrWhiteSpace(r.Comment)
                ? (r.Rating >= 4 ? "Dịch vụ tốt, hài lòng." : "Trải nghiệm chưa tốt.")
                : r.Comment;

            var input = new SentimentInput { NormalizedText = NormalizeVietnamese(comment) };
            var pred = _sentimentEngine!.Predict(input);
            var prob = Math.Round(Math.Clamp(GuardMetric(pred.Probability), 0.0, 1.0), 4);

            analyzed.Add(new MlAnalyzedReviewDto
            {
                ReviewId = r.Id,
                CustomerName = r.Customer?.FullName ?? "Khách hàng",
                ServiceName = r.Service?.Name ?? "Dịch vụ PetCare",
                Rating = r.Rating,
                Comment = r.Comment ?? string.Empty,
                Sentiment = pred.PredictedLabel ? "Tích cực" : "Tiêu cực",
                IsPositive = pred.PredictedLabel,
                Probability = prob
            });
        }

        var positiveCount = analyzed.Count(a => a.IsPositive);
        var total = analyzed.Count;
        var negativeCount = total - positiveCount;
        var positiveRate = total > 0 ? Math.Round((double)positiveCount / total, 4) : 0.0;

        return new MlStatusResponse
        {
            Engine = EngineVersion,
            TrainedAt = _trainedAt,
            Models = _modelMetrics.ToList(),
            ReviewSentimentSummary = new MlReviewSentimentSummaryDto
            {
                TotalReviews = total,
                PositiveCount = positiveCount,
                NegativeCount = negativeCount,
                PositiveRate = positiveRate,
                AnalyzedReviews = analyzed
            }
        };
    }

    private void TrainAllModelsInternal()
    {
        var modelDir = Path.Combine(_env.ContentRootPath, "MLModels");
        Directory.CreateDirectory(modelDir);

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PetCareDbContext>();

        var chatMetric = TrainChatIntentModel(modelDir);
        var recommendMetric = TrainServiceRecommenderModel(db, modelDir);
        var sentimentMetric = TrainReviewSentimentModel(db, modelDir);

        _modelMetrics = [chatMetric, recommendMetric, sentimentMetric];
        _trainedAt = DateTimeOffset.UtcNow;

        _logger.LogInformation(
            "Trained 3 ML.NET models successfully at {TrainedAt}. Accuracies: Chat={ChatAcc}, Recommender={RecAcc}, Sentiment={SentAcc}",
            _trainedAt, chatMetric.Accuracy, recommendMetric.Accuracy, sentimentMetric.Accuracy);
    }

    private MlModelMetricDto TrainChatIntentModel(string modelDir)
    {
        var samples = BuildChatIntentSamples();
        var dataView = _mlContext.Data.LoadFromEnumerable(samples);
        var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2, seed: 42);

        var pipeline = _mlContext.Transforms.Conversion.MapValueToKey("Label", nameof(ChatIntentInput.Intent))
            .Append(_mlContext.Transforms.Text.FeaturizeText("Features", nameof(ChatIntentInput.NormalizedText)))
            .Append(_mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy("Label", "Features"))
            .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        var evalModel = pipeline.Fit(split.TrainSet);
        var testPredictions = evalModel.Transform(split.TestSet);
        var metrics = _mlContext.MulticlassClassification.Evaluate(testPredictions, labelColumnName: "Label");

        var fullModel = pipeline.Fit(dataView);
        const string modelFile = "chat_intent_model.zip";
        var modelPath = Path.Combine(modelDir, modelFile);
        _mlContext.Model.Save(fullModel, dataView.Schema, modelPath);

        _chatEngine?.Dispose();
        _chatEngine = _mlContext.Model.CreatePredictionEngine<ChatIntentInput, ChatIntentPrediction>(fullModel);

        return new MlModelMetricDto
        {
            Name = "Chat Intent Classifier",
            Algorithm = "SdcaMaximumEntropy (Multiclass + FeaturizeText)",
            TrainingSamples = samples.Count,
            Accuracy = Math.Round(GuardMetric(metrics.MicroAccuracy), 4),
            MacroAccuracy = Math.Round(GuardMetric(metrics.MacroAccuracy), 4),
            F1Score = null,
            ModelFile = modelFile
        };
    }

    private MlModelMetricDto TrainServiceRecommenderModel(PetCareDbContext db, string modelDir)
    {
        var samples = BuildServiceRecommenderSamples(db);
        var dataView = _mlContext.Data.LoadFromEnumerable(samples);
        var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2, seed: 42);

        var pipeline = _mlContext.Transforms.Conversion.MapValueToKey("Label", nameof(ServiceRecommendInput.CategorySlug))
            .Append(_mlContext.Transforms.Categorical.OneHotEncoding("SpeciesEncoded", nameof(ServiceRecommendInput.Species)))
            .Append(_mlContext.Transforms.NormalizeMinMax("WeightNorm", nameof(ServiceRecommendInput.WeightKg)))
            .Append(_mlContext.Transforms.NormalizeMinMax("AgeNorm", nameof(ServiceRecommendInput.AgeMonths)))
            .Append(_mlContext.Transforms.Text.FeaturizeText("NotesFeatures", nameof(ServiceRecommendInput.NormalizedNotes)))
            .Append(_mlContext.Transforms.Concatenate("Features", "SpeciesEncoded", "WeightNorm", "AgeNorm", "NotesFeatures"))
            .Append(_mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy("Label", "Features"))
            .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        var evalModel = pipeline.Fit(split.TrainSet);
        var testPredictions = evalModel.Transform(split.TestSet);
        var metrics = _mlContext.MulticlassClassification.Evaluate(testPredictions, labelColumnName: "Label");

        var fullModel = pipeline.Fit(dataView);
        const string modelFile = "service_recommender_model.zip";
        var modelPath = Path.Combine(modelDir, modelFile);
        _mlContext.Model.Save(fullModel, dataView.Schema, modelPath);

        _recommendEngine?.Dispose();
        _recommendEngine = _mlContext.Model.CreatePredictionEngine<ServiceRecommendInput, ServiceRecommendPrediction>(fullModel);

        return new MlModelMetricDto
        {
            Name = "Service Category Recommender",
            Algorithm = "SdcaMaximumEntropy (Multiclass + OneHot + FeaturizeText)",
            TrainingSamples = samples.Count,
            Accuracy = Math.Round(GuardMetric(metrics.MicroAccuracy), 4),
            MacroAccuracy = Math.Round(GuardMetric(metrics.MacroAccuracy), 4),
            F1Score = null,
            ModelFile = modelFile
        };
    }

    private MlModelMetricDto TrainReviewSentimentModel(PetCareDbContext db, string modelDir)
    {
        var samples = BuildReviewSentimentSamples(db);
        var dataView = _mlContext.Data.LoadFromEnumerable(samples);
        var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2, seed: 42);

        var pipeline = _mlContext.Transforms.Text.FeaturizeText("Features", nameof(SentimentInput.NormalizedText))
            .Append(_mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(
                labelColumnName: nameof(SentimentInput.Label),
                featureColumnName: "Features"));

        var evalModel = pipeline.Fit(split.TrainSet);
        var testPredictions = evalModel.Transform(split.TestSet);
        var metrics = _mlContext.BinaryClassification.Evaluate(testPredictions, labelColumnName: nameof(SentimentInput.Label));

        var fullModel = pipeline.Fit(dataView);
        const string modelFile = "review_sentiment_model.zip";
        var modelPath = Path.Combine(modelDir, modelFile);
        _mlContext.Model.Save(fullModel, dataView.Schema, modelPath);

        _sentimentEngine?.Dispose();
        _sentimentEngine = _mlContext.Model.CreatePredictionEngine<SentimentInput, SentimentPrediction>(fullModel);

        return new MlModelMetricDto
        {
            Name = "Review Sentiment Analyzer",
            Algorithm = "SdcaLogisticRegression (Binary + FeaturizeText)",
            TrainingSamples = samples.Count,
            Accuracy = Math.Round(GuardMetric(metrics.Accuracy), 4),
            MacroAccuracy = null,
            F1Score = Math.Round(GuardMetric(metrics.F1Score), 4),
            ModelFile = modelFile
        };
    }

    private static Dictionary<string, double> ExtractClassScores(
        DataViewSchema schema,
        float[]? scores,
        string predictedLabel)
    {
        var result = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (scores is null || scores.Length == 0)
        {
            result[predictedLabel] = 0.75;
            return result;
        }

        VBuffer<ReadOnlyMemory<char>> slotNames = default;
        var scoreColumn = schema.GetColumnOrNull("Score");
        if (scoreColumn.HasValue && scoreColumn.Value.HasSlotNames())
        {
            scoreColumn.Value.GetSlotNames(ref slotNames);
        }
        else
        {
            var labelColumn = schema.GetColumnOrNull("Label");
            if (labelColumn.HasValue && labelColumn.Value.HasKeyValues())
            {
                labelColumn.Value.GetKeyValues(ref slotNames);
            }
        }

        var values = slotNames.DenseValues().ToArray();
        if (values.Length == scores.Length)
        {
            for (var i = 0; i < scores.Length; i++)
            {
                var key = values[i].ToString();
                if (!string.IsNullOrWhiteSpace(key))
                {
                    result[key] = GuardMetric(scores[i]);
                }
            }
        }

        if (result.Count == 0)
        {
            result[predictedLabel] = GuardMetric(scores.Max());
        }

        return result;
    }

    private static double GuardMetric(double value)
        => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : value;

    private static List<ChatIntentInput> BuildChatIntentSamples()
    {
        var raw = new (string Intent, string Text)[]
        {
            // greeting (14)
            ("greeting", "xin chào"),
            ("greeting", "chào bạn shop ơi"),
            ("greeting", "hello petcare hub"),
            ("greeting", "hi tư vấn giúp mình với"),
            ("greeting", "bạn có thể giúp gì cho tôi"),
            ("greeting", "petcare hub mở cửa mấy giờ"),
            ("greeting", "alo có ai ở đây hỗ trợ không"),
            ("greeting", "chào buổi sáng"),
            ("greeting", "chào buổi chiều phòng khám"),
            ("greeting", "tôi cần được tư vấn dịch vụ"),
            ("greeting", "xin hỏi địa chỉ phòng khám ở đâu"),
            ("greeting", "hỗ trợ khách hàng mới"),
            ("greeting", "cảm ơn bạn nhiều nhé"),
            ("greeting", "chào trợ lý ảo petcare"),

            // price_inquiry (15)
            ("price_inquiry", "bảng giá dịch vụ"),
            ("price_inquiry", "giá tắm chó bao nhiêu tiền"),
            ("price_inquiry", "chi phí khám tổng quát là bao nhiêu"),
            ("price_inquiry", "giá tiêm phòng vaccine cho mèo"),
            ("price_inquiry", "dịch vụ cắt tỉa lông giá sao"),
            ("price_inquiry", "bảng giá khách sạn thú cưng"),
            ("price_inquiry", "liệu trình spa bùn khoáng giá bao nhiêu"),
            ("price_inquiry", "chi phí cạo vôi răng cho chó"),
            ("price_inquiry", "tẩy giun bao nhiêu tiền"),
            ("price_inquiry", "báo giá tất cả dịch vụ chăm sóc thú cưng"),
            ("price_inquiry", "dịch vụ nào giá rẻ nhất"),
            ("price_inquiry", "giá trông giữ ban ngày daycare"),
            ("price_inquiry", "hỏi giá siêu âm ổ bụng cho mèo"),
            ("price_inquiry", "chi phí grooming trọn gói cho poodle"),
            ("price_inquiry", "giá dịch vụ có đắt không"),

            // grooming_spa (15)
            ("grooming_spa", "chó cần tắm và cắt tỉa lông"),
            ("grooming_spa", "tạo kiểu lông poodle dáng teddy bear"),
            ("grooming_spa", "mèo rụng lông nhiều cần chải lông"),
            ("grooming_spa", "cắt móng vệ sinh tai và vắt tuyến hôi"),
            ("grooming_spa", "dịch vụ tắm gội thảo dược dịu nhẹ"),
            ("grooming_spa", "spa bùn khoáng massage thư giãn"),
            ("grooming_spa", "bé bị hôi lông muốn đi tắm sạch sẽ"),
            ("grooming_spa", "gói grooming toàn diện cho mèo"),
            ("grooming_spa", "tỉa gọn lông bàn chân và mông cho corgi"),
            ("grooming_spa", "chó lông xoăn bị rối cần chải kỹ"),
            ("grooming_spa", "muốn đặt lịch làm đẹp spa cho cún"),
            ("grooming_spa", "sấy tạo phồng lông và dưỡng ẩm da"),
            ("grooming_spa", "tắm khử dầu thừa cho mèo anh lông ngắn"),
            ("grooming_spa", "ngâm bồn sục ozone phục hồi lông khô"),
            ("grooming_spa", "cắt tỉa lông salon thẩm mỹ cho chó"),

            // vet_health (16)
            ("vet_health", "chó bị ngứa da gãi liên tục"),
            ("vet_health", "chó bị ngứa da nên chọn dịch vụ nào"),
            ("vet_health", "mèo bị nôn ói bỏ ăn mệt mỏi"),
            ("vet_health", "bé bị tiêu chảy cần bác sĩ khám"),
            ("vet_health", "chó ho khò khè thở gấp"),
            ("vet_health", "khám sức khỏe tổng quát định kỳ"),
            ("vet_health", "bé bị đau chân đi khập khiễng"),
            ("vet_health", "chó bị hôi miệng nhiều cao răng"),
            ("vet_health", "siêu âm ổ bụng kiểm tra thai kỳ cho mèo"),
            ("vet_health", "mèo bị chảy nước mắt viêm tai có mủ"),
            ("vet_health", "cạo vôi răng siêu âm và chăm sóc nha khoa"),
            ("vet_health", "thú cưng bị rụng lông từng mảng mẩn đỏ"),
            ("vet_health", "cần bác sĩ thú y chẩn đoán bệnh"),
            ("vet_health", "khám dinh dưỡng và kiểm tra xương khớp"),
            ("vet_health", "chó mèo bị sốt lừ đừ không chịu ăn uống"),
            ("vet_health", "bé bị nấm da kích ứng cần điều trị"),

            // vaccination (15)
            ("vaccination", "tư vấn tiêm phòng vaccine cho chó"),
            ("vaccination", "tiêm vaccine 7 bệnh cho chó con"),
            ("vaccination", "tiêm phòng 4 bệnh cho mèo"),
            ("vaccination", "lịch tẩy giun định kỳ cho thú cưng"),
            ("vaccination", "chó bị ve rận bọ chét cần nhỏ gáy"),
            ("vaccination", "khi nào cần tiêm nhắc lại vaccine"),
            ("vaccination", "tẩy ký sinh trùng theo cân nặng"),
            ("vaccination", "chích ngừa dại và bệnh truyền nhiễm"),
            ("vaccination", "mèo con mấy tháng tiêm mũi 1"),
            ("vaccination", "đăng ký tiêm chủng làm sổ theo dõi"),
            ("vaccination", "phòng bệnh care parvo viêm gan cho cún"),
            ("vaccination", "phòng bệnh giảm bạch cầu calici cho mèo"),
            ("vaccination", "thuốc nhỏ gáy phòng ve rận bọ chét"),
            ("vaccination", "xét nghiệm máu và tiêm vaccine định kỳ"),
            ("vaccination", "lịch tiêm phòng cho bé mèo mới đón về"),

            // pet_hotel (14)
            ("pet_hotel", "gửi thú cưng qua đêm khách sạn"),
            ("pet_hotel", "đi công tác cần chỗ trông giữ chó mèo"),
            ("pet_hotel", "phòng vip khách sạn thú cưng có điều hòa"),
            ("pet_hotel", "trông giữ ban ngày daycare khi đi làm"),
            ("pet_hotel", "lưu trú thú cưng dịp cuối tuần lễ tết"),
            ("pet_hotel", "khách sạn chó mèo có camera theo dõi không"),
            ("pet_hotel", "chế độ ăn khi gửi khách sạn thú cưng"),
            ("pet_hotel", "nhận trông mèo mấy ngày khi chủ đi du lịch"),
            ("pet_hotel", "gửi cún đi xa vài hôm có người dạo chơi không"),
            ("pet_hotel", "phòng riêng khử khuẩn uv cho thú cưng"),
            ("pet_hotel", "chỗ gửi chó uy tín sạch sẽ an toàn"),
            ("pet_hotel", "không gian vận động daycare có giám sát"),
            ("pet_hotel", "nhà có việc bận cần gửi bé cả ngày"),
            ("pet_hotel", "đặt phòng khách sạn lưu trú cho mèo"),

            // booking_slots (15)
            ("booking_slots", "còn giờ trống không"),
            ("booking_slots", "hôm nay còn khung giờ nào đặt lịch"),
            ("booking_slots", "ngày mai buổi sáng có lịch trống không"),
            ("booking_slots", "lịch làm việc các khung giờ trong ngày"),
            ("booking_slots", "muốn đặt lịch hẹn cho thú cưng"),
            ("booking_slots", "cách đặt lịch online trên website"),
            ("booking_slots", "khung giờ 09:30 còn trống không"),
            ("booking_slots", "chiều nay 14:30 đặt lịch được không"),
            ("booking_slots", "kiểm tra slot trống ngày mai"),
            ("booking_slots", "có cần đặt lịch trước khi đến không"),
            ("booking_slots", "hướng dẫn đặt lịch khám cho chó"),
            ("booking_slots", "xem lịch trống của bác sĩ hôm nay"),
            ("booking_slots", "đặt lịch hẹn cuối tuần khung giờ nào vắng"),
            ("booking_slots", "còn slot 15:30 hoặc 16:30 không"),
            ("booking_slots", "tôi muốn chọn ngày giờ để đặt hẹn"),

            // staff_info (14)
            ("staff_info", "danh sách bác sĩ thú y tại phòng khám"),
            ("staff_info", "ai là chuyên viên grooming giỏi"),
            ("staff_info", "bác sĩ nào chuyên nội khoa và tiêm phòng"),
            ("staff_info", "giới thiệu đội ngũ nhân viên petcare hub"),
            ("staff_info", "có bác sĩ ngoại khoa và dinh dưỡng không"),
            ("staff_info", "chuyên viên spa là ai"),
            ("staff_info", "chọn bác sĩ trần quang minh khám có được không"),
            ("staff_info", "thông tin chuyên môn bác sĩ thú y"),
            ("staff_info", "đội ngũ chuyên gia chăm sóc thú cưng"),
            ("staff_info", "nhân viên có kinh nghiệm chăm mèo nhát không"),
            ("staff_info", "ai phụ trách cắt tỉa tạo kiểu lông"),
            ("staff_info", "bác sĩ phạm gia hùng chuyên về gì"),
            ("staff_info", "chuyên viên lê thị ngọc lan làm dịch vụ nào"),
            ("staff_info", "xem danh sách bác sĩ và nhân viên hiện có")
        };

        return raw.Select(r => new ChatIntentInput
        {
            Intent = r.Intent,
            NormalizedText = NormalizeVietnamese(r.Text)
        }).ToList();
    }

    private static List<ServiceRecommendInput> BuildServiceRecommenderSamples(PetCareDbContext db)
    {
        var raw = new (string Species, float WeightKg, float AgeMonths, string Notes, string CategorySlug)[]
        {
            // tam-grooming (24)
            ("Dog", 10f, 18f, "tắm gội sạch sẽ cắt móng vệ sinh tai", "tam-grooming"),
            ("Dog", 5f, 12f, "poodle lông xoăn dài cần cắt tỉa tạo kiểu", "tam-grooming"),
            ("Dog", 12f, 24f, "corgi rụng lông nhiều cần tắm và tỉa gọn", "tam-grooming"),
            ("Dog", 25f, 30f, "golden lông dày bám bụi cần tắm sấy tạo phồng", "tam-grooming"),
            ("Dog", 4f, 10f, "pomeranian tỉa lông tròn salon cắt móng", "tam-grooming"),
            ("Dog", 8f, 15f, "nhạy cảm với xà phòng hương liệu mạnh cần tắm thảo dược", "tam-grooming"),
            ("Dog", 15f, 36f, "vắt tuyến hôi vệ sinh tai và dũa móng cho chó", "tam-grooming"),
            ("Dog", 6f, 20f, "lông bị bết rối sau khi đi chơi ngoài trời", "tam-grooming"),
            ("Cat", 4f, 14f, "mèo anh lông ngắn rụng lông tơ nhiều cần chải lông", "tam-grooming"),
            ("Cat", 3.5f, 9f, "mèo nhát cần cắt móng và vệ sinh tai mắt nhẹ nhàng", "tam-grooming"),
            ("Cat", 5f, 24f, "mèo lông dài bị dầu thừa bết lông đuôi cần tắm khử dầu", "tam-grooming"),
            ("Cat", 4.2f, 18f, "grooming toàn diện cho mèo sạch sẽ không stress", "tam-grooming"),
            ("Cat", 3f, 8f, "vệ sinh tai cắt dũa móng và chải lông rụng", "tam-grooming"),
            ("Dog", 9f, 22f, "tỉa gọn lông bàn chân vùng bụng và mông", "tam-grooming"),
            ("Dog", 18f, 40f, "chó bị hôi lông cần tắm sạch sấy khô", "tam-grooming"),
            ("Cat", 4.5f, 28f, "mèo ragdoll lông dài cần chải gỡ rối và tắm", "tam-grooming"),
            ("Dog", 7f, 16f, "tạo kiểu lông teddy bear cho chó cảnh", "tam-grooming"),
            ("Dog", 11f, 32f, "làm sạch lông và vệ sinh cơ bản hàng tháng", "tam-grooming"),
            ("Cat", 3.8f, 12f, "chải lông chết cho mèo để hạn chế búi lông", "tam-grooming"),
            ("Dog", 20f, 26f, "tắm gội thảo dược dịu nhẹ không kích ứng da", "tam-grooming"),
            ("Dog", 5.5f, 14f, "cắt tỉa lông mặt gọn gàng cho cún", "tam-grooming"),
            ("Cat", 4.8f, 36f, "tắm vệ sinh toàn thân cho mèo sống trong nhà", "tam-grooming"),
            ("Dog", 14f, 20f, "chó năng động bị lấm bẩn cần tắm vệ sinh", "tam-grooming"),
            ("All", 6f, 18f, "vệ sinh tai móng và tắm gội sạch sẽ định kỳ", "tam-grooming"),

            // kham-dieu-tri-thu-y (26)
            ("Dog", 11f, 24f, "chó bị ngứa da gãi nhiều nổi mẩn đỏ rụng lông", "kham-dieu-tri-thu-y"),
            ("Dog", 26f, 36f, "chó bị hôi miệng mảng bám cao răng viêm nướu", "kham-dieu-tri-thu-y"),
            ("Dog", 8f, 48f, "chó già đi khập khiễng đau khớp háng cần khám", "kham-dieu-tri-thu-y"),
            ("Dog", 12f, 18f, "bé bị tiêu chảy nôn ói bỏ ăn lừ đừ", "kham-dieu-tri-thu-y"),
            ("Dog", 5f, 30f, "khám sức khỏe tổng quát tim phổi răng miệng định kỳ", "kham-dieu-tri-thu-y"),
            ("Dog", 16f, 42f, "chó ho khò khè sốt cao mệt mỏi thở dốc", "kham-dieu-tri-thu-y"),
            ("Dog", 9f, 20f, "cạo vôi răng siêu âm và đánh bóng men răng", "kham-dieu-tri-thu-y"),
            ("Cat", 4f, 24f, "mèo bị chảy nước mắt viêm tai lắc đầu liên tục", "kham-dieu-tri-thu-y"),
            ("Cat", 4.5f, 30f, "siêu âm ổ bụng kiểm tra thai kỳ cho mèo", "kham-dieu-tri-thu-y"),
            ("Cat", 3.5f, 16f, "mèo bỏ ăn nôn mửa đi ngoài phân lỏng", "kham-dieu-tri-thu-y"),
            ("Cat", 5f, 60f, "mèo lớn tuổi tiểu khó cần siêu âm và khám nội khoa", "kham-dieu-tri-thu-y"),
            ("Cat", 4.2f, 22f, "dị ứng thức ăn hải sản nổi mẩn ngứa da", "kham-dieu-tri-thu-y"),
            ("Dog", 22f, 54f, "kiểm tra xương khớp và tư vấn dinh dưỡng cho chó lớn", "kham-dieu-tri-thu-y"),
            ("Dog", 7f, 14f, "bị nấm da viêm da có vảy cần bác sĩ thú y khám", "kham-dieu-tri-thu-y"),
            ("Cat", 3.8f, 19f, "khám tổng quát sức khỏe định kỳ và kiểm tra cân nặng", "kham-dieu-tri-thu-y"),
            ("Dog", 13f, 28f, "chó bị đau bụng chướng hơi cần siêu âm chẩn đoán", "kham-dieu-tri-thu-y"),
            ("Cat", 4.1f, 35f, "mèo bị cao răng hôi miệng sưng lợi", "kham-dieu-tri-thu-y"),
            ("Dog", 10f, 12f, "chó bị trầy xước vết thương ngoài da cần điều trị", "kham-dieu-tri-thu-y"),
            ("Cat", 2.9f, 10f, "mèo con ho hắt hơi sổ mũi kéo dài", "kham-dieu-tri-thu-y"),
            ("Dog", 19f, 45f, "kiểm tra tim mạch và nội tạng bằng siêu âm", "kham-dieu-tri-thu-y"),
            ("Cat", 4.6f, 26f, "mèo bị stress tiểu buốt cần bác sĩ kiểm tra", "kham-dieu-tri-thu-y"),
            ("Dog", 6f, 32f, "đau mắt đỏ có ghèn nhiều cần khám chuyên khoa", "kham-dieu-tri-thu-y"),
            ("Dog", 28f, 70f, "chó cao tuổi sụt cân mệt mỏi cần khám bệnh", "kham-dieu-tri-thu-y"),
            ("Cat", 5.2f, 48f, "mèo béo phì cần khám tổng quát và tư vấn dinh dưỡng", "kham-dieu-tri-thu-y"),
            ("All", 8f, 24f, "khám bệnh chẩn đoán triệu chứng bất thường ở thú cưng", "kham-dieu-tri-thu-y"),
            ("Dog", 15f, 20f, "ngứa tai gãi tai có mùi hôi nghi viêm tai", "kham-dieu-tri-thu-y"),

            // tiem-phong-xet-nghiem (25)
            ("Dog", 3.5f, 3f, "chó con mới đón về cần tiêm vaccine 7 bệnh mũi đầu", "tiem-phong-xet-nghiem"),
            ("Dog", 11f, 15f, "đến hẹn tiêm nhắc lại vaccine 7 bệnh cho chó", "tiem-phong-xet-nghiem"),
            ("Dog", 8f, 6f, "tẩy giun định kỳ 3 tháng một lần theo cân nặng", "tiem-phong-xet-nghiem"),
            ("Dog", 14f, 18f, "chó đi công viên bị ve rận bọ chét cần nhỏ gáy phòng ký sinh trùng", "tiem-phong-xet-nghiem"),
            ("Cat", 1.8f, 3f, "mèo con cần tiêm vaccine 4 bệnh mũi 1", "tiem-phong-xet-nghiem"),
            ("Cat", 4.2f, 14f, "tiêm nhắc lại vaccine 4 bệnh fvrcp hàng năm cho mèo", "tiem-phong-xet-nghiem"),
            ("Cat", 3.1f, 5f, "mèo con cần theo dõi lịch tẩy giun định kỳ", "tiem-phong-xet-nghiem"),
            ("Cat", 4.5f, 20f, "tẩy nội ký sinh trùng và phòng rận tai cho mèo", "tiem-phong-xet-nghiem"),
            ("Dog", 25f, 24f, "tiêm phòng dại và vaccine tổng hợp hàng năm", "tiem-phong-xet-nghiem"),
            ("Dog", 5f, 4f, "chích ngừa phòng bệnh care và parvo cho cún con", "tiem-phong-xet-nghiem"),
            ("Cat", 2.5f, 4f, "tiêm ngừa bệnh giảm bạch cầu và calici cho mèo", "tiem-phong-xet-nghiem"),
            ("Dog", 12f, 10f, "nhỏ gáy trị ve rận bọ chét và tẩy giun sán", "tiem-phong-xet-nghiem"),
            ("Cat", 3.6f, 12f, "xét nghiệm máu định kỳ và tiêm phòng nhắc lại", "tiem-phong-xet-nghiem"),
            ("Dog", 9f, 8f, "cần sổ theo dõi tiêm phòng điện tử và tẩy giun", "tiem-phong-xet-nghiem"),
            ("Cat", 4f, 16f, "phòng ngừa ký sinh trùng ngoài da cho mèo", "tiem-phong-xet-nghiem"),
            ("Dog", 4f, 2.5f, "chó 2 tháng tuổi tiêm mũi đầu tiên và xổ giun", "tiem-phong-xet-nghiem"),
            ("Cat", 1.5f, 2.5f, "mèo 2 tháng tuổi tiêm phòng và tẩy giun lần đầu", "tiem-phong-xet-nghiem"),
            ("Dog", 18f, 36f, "tới hạn tái chủng vaccine năm cho chó trưởng thành", "tiem-phong-xet-nghiem"),
            ("Cat", 4.8f, 24f, "tiêm nhắc lại mũi phòng bệnh truyền nhiễm cho mèo", "tiem-phong-xet-nghiem"),
            ("Dog", 7f, 12f, "phát hiện ve rận bám trên lông cần xử lý ký sinh trùng", "tiem-phong-xet-nghiem"),
            ("Dog", 20f, 30f, "uống thuốc tẩy giun định kỳ quý mới", "tiem-phong-xet-nghiem"),
            ("Cat", 3.2f, 7f, "hẹn tái chủng mũi 2 vaccine 4 bệnh cho mèo", "tiem-phong-xet-nghiem"),
            ("Dog", 6f, 5f, "tiêm phòng lepto và viêm gan truyền nhiễm", "tiem-phong-xet-nghiem"),
            ("Cat", 3.9f, 15f, "kiểm tra ký sinh trùng đường ruột và tẩy giun", "tiem-phong-xet-nghiem"),
            ("All", 5f, 6f, "tiêm vaccine định kỳ và tẩy giun phòng bệnh", "tiem-phong-xet-nghiem"),

            // khach-san-thu-cung (25)
            ("Dog", 10f, 20f, "gia đình đi du lịch 3 ngày cần gửi khách sạn thú cưng", "khach-san-thu-cung"),
            ("Dog", 25f, 30f, "đi công tác cuối tuần muốn đặt phòng vip lưu trú cho chó", "khach-san-thu-cung"),
            ("Dog", 6f, 14f, "bận đi làm cả ngày cần gửi trông giữ ban ngày daycare", "khach-san-thu-cung"),
            ("Cat", 4f, 18f, "về quê dịp lễ cần gửi mèo ở khách sạn phòng điều hòa", "khach-san-thu-cung"),
            ("Cat", 4.5f, 24f, "tìm chỗ trông giữ mèo sạch sẽ có camera theo dõi", "khach-san-thu-cung"),
            ("Dog", 12f, 26f, "gửi bé qua đêm phòng riêng khử khuẩn và 2 bữa ăn", "khach-san-thu-cung"),
            ("Dog", 8f, 16f, "nhà có việc bận cần dịch vụ trông giữ vui chơi ban ngày", "khach-san-thu-cung"),
            ("Cat", 3.5f, 12f, "gửi mèo lưu trú dài ngày khi chủ đi công tác", "khach-san-thu-cung"),
            ("Dog", 15f, 32f, "đặt phòng khách sạn có nhân viên dắt đi dạo mỗi ngày", "khach-san-thu-cung"),
            ("Cat", 5f, 36f, "lưu trú mèo trong phòng yên tĩnh mát mẻ 24/7", "khach-san-thu-cung"),
            ("Dog", 4.5f, 10f, "gửi cún ở daycare để bé vui chơi vận động có giám sát", "khach-san-thu-cung"),
            ("Dog", 20f, 28f, "cần chỗ trông chó 5 ngày có chế độ ăn riêng", "khach-san-thu-cung"),
            ("Cat", 4.2f, 22f, "gửi mèo ban ngày khi sửa nhà ồn ào", "khach-san-thu-cung"),
            ("Dog", 9f, 19f, "thuê phòng vip khách sạn thú cưng 1 ngày qua đêm", "khach-san-thu-cung"),
            ("Cat", 3.8f, 15f, "trông giữ mèo cuối tuần khi đi vắng", "khach-san-thu-cung"),
            ("Dog", 7f, 24f, "chủ đi xa cần gửi chăm sóc ăn ngủ tại khách sạn", "khach-san-thu-cung"),
            ("Dog", 16f, 34f, "đặt chỗ daycare cho chó giao lưu vận động ban ngày", "khach-san-thu-cung"),
            ("Cat", 4.7f, 29f, "gửi mèo dị ứng hải sản cần phòng riêng và thực đơn riêng", "khach-san-thu-cung"),
            ("Dog", 11f, 21f, "gửi thú cưng qua đêm dịp tết lễ", "khach-san-thu-cung"),
            ("Cat", 3.3f, 11f, "cần người trông coi mèo trong ngày khi bận họp", "khach-san-thu-cung"),
            ("Dog", 22f, 40f, "lưu trú chó lớn ở phòng rộng thoáng mát có điều hòa", "khach-san-thu-cung"),
            ("Cat", 4.4f, 20f, "gửi khách sạn thú cưng có cập nhật hình ảnh camera", "khach-san-thu-cung"),
            ("Dog", 5.5f, 13f, "trông giữ ban ngày an toàn cho chó nhỏ", "khach-san-thu-cung"),
            ("Cat", 4.9f, 30f, "đặt phòng khách sạn thú cưng 2 ngày cuối tuần", "khach-san-thu-cung"),
            ("All", 7f, 20f, "cần gửi lưu trú khách sạn hoặc trông giữ ban ngày", "khach-san-thu-cung"),

            // spa-huan-luyen (25)
            ("Dog", 5f, 18f, "lông xoăn bị khô xơ muốn làm liệu trình spa bùn khoáng", "spa-huan-luyen"),
            ("Dog", 12f, 36f, "chó vận động nhiều mỏi cơ muốn massage thư giãn ngâm bồn sục", "spa-huan-luyen"),
            ("Dog", 26f, 48f, "chó lớn cần thư giãn cơ khớp với bồn sục ozone và massage", "spa-huan-luyen"),
            ("Cat", 4.5f, 24f, "mèo bị stress căng thẳng cần spa thư giãn nhẹ nhàng", "spa-huan-luyen"),
            ("Dog", 8f, 20f, "muốn ủ bùn khoáng biển chết dưỡng ẩm da lông cho cún", "spa-huan-luyen"),
            ("Dog", 10f, 30f, "chó da khô bong vảy muốn phục hồi lông mềm mượt bằng spa", "spa-huan-luyen"),
            ("Cat", 4f, 16f, "dưỡng ẩm lông mềm mượt cho mèo bằng liệu trình spa cao cấp", "spa-huan-luyen"),
            ("Dog", 4.8f, 18f, "poodle lông khô phần đuôi cần ủ khoáng và massage thư giãn", "spa-huan-luyen"),
            ("Dog", 15f, 42f, "chó sau ốm cần phục hồi thư giãn cơ khớp nhẹ nhàng", "spa-huan-luyen"),
            ("Cat", 4.8f, 28f, "spa cao cấp thư giãn cho mèo cưng nhân dịp cuối tuần", "spa-huan-luyen"),
            ("Dog", 7f, 14f, "tắm sục ozone thải độc da và dưỡng lông óng mượt", "spa-huan-luyen"),
            ("Dog", 18f, 52f, "massage giảm căng thẳng cơ khớp cho chó trưởng thành", "spa-huan-luyen"),
            ("Dog", 6f, 12f, "trải nghiệm gói spa bùn khoáng làm đẹp toàn diện", "spa-huan-luyen"),
            ("Cat", 3.9f, 22f, "massage thư giãn và ủ dưỡng lông cho mèo lông dài", "spa-huan-luyen"),
            ("Dog", 11f, 26f, "corgi muốn ngâm bồn sục ozone thư giãn và dưỡng da", "spa-huan-luyen"),
            ("Dog", 24f, 60f, "liệu trình spa phục hồi thể lực và chăm sóc da lông chuyên sâu", "spa-huan-luyen"),
            ("Cat", 4.3f, 19f, "thư giãn spa giảm rụng lông và dưỡng mượt", "spa-huan-luyen"),
            ("Dog", 9f, 22f, "ủ bùn khoáng tự nhiên giúp lông bóng khỏe", "spa-huan-luyen"),
            ("Dog", 13f, 34f, "thư giãn toàn thân bằng massage chuyên nghiệp cho thú cưng", "spa-huan-luyen"),
            ("Cat", 5.1f, 32f, "liệu trình chăm sóc thư giãn spa yên tĩnh cho mèo", "spa-huan-luyen"),
            ("Dog", 5.2f, 15f, "huấn luyện và spa thư giãn giúp bé ngoan ngoãn hơn", "spa-huan-luyen"),
            ("Dog", 17f, 38f, "ngâm bồn sục khoáng phục hồi lông hư tổn", "spa-huan-luyen"),
            ("Cat", 3.6f, 14f, "chăm sóc spa thư giãn dịu nhẹ cho mèo nhạy cảm", "spa-huan-luyen"),
            ("Dog", 14f, 28f, "tặng bé buổi spa bùn khoáng và massage thư giãn", "spa-huan-luyen"),
            ("All", 8f, 24f, "liệu trình spa bùn khoáng ngâm ozone và massage thư giãn", "spa-huan-luyen")
        };

        var samples = raw.Select(r => new ServiceRecommendInput
        {
            Species = r.Species,
            WeightKg = r.WeightKg,
            AgeMonths = r.AgeMonths,
            NormalizedNotes = NormalizeVietnamese(r.Notes),
            CategorySlug = r.CategorySlug
        }).ToList();

        // Augment with real DB appointments + pet profiles when available
        var dbAppointments = db.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Items)
                .ThenInclude(i => i.Service)
                    .ThenInclude(s => s!.Category)
            .Where(a => a.Pet != null && a.Items.Any())
            .ToList();

        var today = DateOnly.FromDateTime(DateTime.Today);
        foreach (var appt in dbAppointments)
        {
            var firstItem = appt.Items.OrderBy(i => i.Id).FirstOrDefault();
            var slug = firstItem?.Service?.Category?.Slug;
            if (string.IsNullOrWhiteSpace(slug) || !ValidCategorySlugs.Contains(slug))
            {
                continue;
            }

            var pet = appt.Pet!;
            var ageMonths = pet.BirthDate.HasValue
                ? Math.Max(1f, (today.DayNumber - pet.BirthDate.Value.DayNumber) / 30f)
                : 18f;

            var combinedNotes = $"{appt.CustomerNotes} {pet.MedicalNotes} {firstItem?.Service?.Name}".Trim();
            samples.Add(new ServiceRecommendInput
            {
                Species = NormalizeSpecies(pet.Species),
                WeightKg = pet.WeightKg.HasValue ? (float)pet.WeightKg.Value : 8f,
                AgeMonths = ageMonths,
                NormalizedNotes = NormalizeVietnamese(combinedNotes),
                CategorySlug = slug
            });
        }

        return samples;
    }

    private static List<SentimentInput> BuildReviewSentimentSamples(PetCareDbContext db)
    {
        var raw = new (bool Label, string Text)[]
        {
            // Positive (45)
            (true, "dịch vụ rất tốt nhân viên nhiệt tình thân thiện"),
            (true, "bác sĩ khám kỹ nhẹ nhàng giải thích rõ ràng"),
            (true, "cắt tỉa lông đẹp bé về nhà thơm tho sạch sẽ"),
            (true, "phòng khám sạch sẽ khử khuẩn gọn gàng chuyên nghiệp"),
            (true, "rất hài lòng sẽ quay lại lần sau và giới thiệu bạn bè"),
            (true, "chuyên viên khéo tay bé không hề bị sợ hay stress"),
            (true, "spa bùn khoáng tuyệt vời lông mềm mượt hẳn"),
            (true, "giá cả hợp lý minh bạch đặt lịch online rất nhanh"),
            (true, "tiêm phòng nhẹ nhàng không đau có sổ theo dõi tiện lợi"),
            (true, "khách sạn thú cưng thoáng mát nhân viên gửi ảnh liên tục"),
            (true, "bác sĩ tận tâm chu đáo chăm sóc như người nhà"),
            (true, "bé rất thích đến đây lần nào cũng vui vẻ"),
            (true, "làm răng sạch sẽ hết hẳn mùi hôi miệng"),
            (true, "tư vấn dinh dưỡng rất hữu ích và chi tiết"),
            (true, "đúng giờ không phải chờ đợi lâu trải nghiệm 5 sao"),
            (true, "nhân viên hiểu tâm lý mèo nhát nhưng vẫn hợp tác suốt buổi"),
            (true, "tắm xong lông bông xù thơm lâu lắm"),
            (true, "dịch vụ tuyệt vời chất lượng vượt mong đợi"),
            (true, "phục vụ chu đáo ân cần nhẹ nhàng với thú cưng"),
            (true, "cảm ơn đội ngũ bác sĩ đã giúp bé khỏe mạnh nhanh chóng"),
            (true, "không gian rộng rãi sạch đẹp không có mùi hôi"),
            (true, "chắc chắn sẽ ủng hộ petcare hub lâu dài"),
            (true, "bé cún nhà mình rất hợp tác nhờ chị grooming dễ thương"),
            (true, "siêu âm nhanh chóng kết quả rõ ràng bác sĩ đọc phim chuẩn"),
            (true, "cắt móng êm ái không làm chảy máu bé rất ngoan"),
            (true, "giá tốt so với chất lượng dịch vụ cao cấp"),
            (true, "nhân viên lễ tân niềm nở hỗ trợ nhiệt tình"),
            (true, "lịch hẹn được xác nhận nhanh gọn đúng khung giờ"),
            (true, "dùng sữa tắm thảo dược dịu nhẹ không gây kích ứng"),
            (true, "rất ưng ý với tạo kiểu teddy bear cho poodle"),
            (true, "tẩy giun nhẹ nhàng hướng dẫn chăm sóc sau đó rất kỹ"),
            (true, "bác sĩ giỏi chuyên môn cao chẩn đoán chính xác"),
            (true, "gửi bé daycare cả ngày về nhà vẫn khỏe khoắn vui tươi"),
            (true, "mọi thứ đều hoàn hảo từ đặt lịch đến lúc đón bé"),
            (true, "dịch vụ chuyên nghiệp đáng tin cậy cho chủ nuôi"),
            (true, "hài lòng tuyệt đối 10 điểm chất lượng"),
            (true, "tuyệt vời lắm ạ shop chăm bé cực kỳ cẩn thận"),
            (true, "lần đầu trải nghiệm nhưng ấn tượng rất tốt"),
            (true, "thuốc nhỏ gáy hiệu quả sạch hết ve rận"),
            (true, "massage thư giãn giúp bé đỡ đau khớp rõ rệt"),
            (true, "đội ngũ y bác sĩ có tâm và giàu kinh nghiệm"),
            (true, "mèo nhà mình sợ nước mà tắm ở đây rất ngoan"),
            (true, "tiện nghi hiện đại camera rõ nét yên tâm khi gửi bé"),
            (true, "nhanh gọn sạch sẽ nhân viên cực kỳ dễ mến"),
            (true, "cảm thấy rất an tâm khi giao thú cưng cho phòng khám"),

            // Negative (45)
            (false, "dịch vụ tệ quá chờ đợi rất lâu mới tới lượt"),
            (false, "nhân viên thái độ khó chịu thiếu nhiệt tình"),
            (false, "cắt lông xấu không đều làm bé bị trầy xước da"),
            (false, "phòng khám bẩn có mùi hôi khó chịu"),
            (false, "giá quá đắt không xứng đáng với chất lượng"),
            (false, "làm ẩu qua loa bé về nhà bị hoảng sợ stress"),
            (false, "không hài lòng chút nào sẽ không quay lại"),
            (false, "đặt lịch rồi mà vẫn phải đợi gần một tiếng"),
            (false, "tắm xong lông vẫn còn ẩm và có mùi hôi"),
            (false, "bác sĩ khám sơ sài không giải thích kỹ bệnh tình"),
            (false, "cắt móng quá sát làm chảy máu chân của bé"),
            (false, "tư vấn không rõ ràng phát sinh thêm nhiều chi phí"),
            (false, "gửi khách sạn về thấy bé sụt cân mệt mỏi"),
            (false, "quá thất vọng về cách phục vụ ở đây"),
            (false, "nhân viên làm mạnh tay khiến mèo hoảng loạn"),
            (false, "dịch vụ kém chất lượng không như quảng cáo"),
            (false, "trả lời tin nhắn chậm trễ hẹn lịch"),
            (false, "tính tiền sai và thái độ không cầu thị"),
            (false, "bé bị kích ứng nổi mẩn đỏ sau khi tắm"),
            (false, "khuyên mọi người cân nhắc trước khi đến"),
            (false, "rất bực mình vì quy trình làm việc lộn xộn"),
            (false, "vệ sinh tai chưa sạch vẫn còn ráy tai nhiều"),
            (false, "bác sĩ đến muộn làm lỡ hết công việc của khách"),
            (false, "không gian chật hẹp ồn ào khiến thú cưng sợ hãi"),
            (false, "trải nghiệm tồi tệ nhất từ trước đến nay"),
            (false, "nhân viên thiếu kinh nghiệm xử lý chó lớn"),
            (false, "camera khách sạn bị lỗi không xem được bé"),
            (false, "giá cao mà dịch vụ bình thường không có gì nổi bật"),
            (false, "làm ăn thiếu trách nhiệm quên lịch hẹn của khách"),
            (false, "cắt tỉa nham nhở hỏng hết dáng lông của poodle"),
            (false, "thái độ phục vụ thờ ơ lạnh nhạt với khách hàng"),
            (false, "chất lượng đi xuống rất nhiều so với trước đây"),
            (false, "bé về nhà bỏ ăn lừ đừ vì bị stress nặng"),
            (false, "dùng dầu gội gây ngứa cho da nhạy cảm"),
            (false, "không chuyên nghiệp hủy lịch sát giờ mà không báo trước"),
            (false, "điều hòa phòng lưu trú không mát làm bé nóng"),
            (false, "làm răng xong bé vẫn bị hôi và sưng lợi nặng"),
            (false, "khám mãi không ra bệnh tốn tiền vô ích"),
            (false, "rất chán nhân viên chỉ bấm điện thoại không để ý bé"),
            (false, "thất vọng tràn trề mất tiền mà nhận lại dịch vụ kém"),
            (false, "phản hồi góp ý nhưng không thấy tiếp thu"),
            (false, "sấy lông chưa khô hẳn dễ gây nấm da"),
            (false, "làm quá lâu mất cả buổi chiều"),
            (false, "tệ không chấp nhận được một sao cũng thấy nhiều"),
            (false, "quá ồn ào lộn xộn và thiếu vệ sinh")
        };

        var samples = raw.Select(r => new SentimentInput
        {
            Label = r.Label,
            NormalizedText = NormalizeVietnamese(r.Text)
        }).ToList();

        // Augment with real DB Reviews where Rating >= 4 (positive) or Rating <= 2 (negative)
        var dbReviews = db.Reviews
            .AsNoTracking()
            .Where(r => !string.IsNullOrWhiteSpace(r.Comment) && (r.Rating >= 4 || r.Rating <= 2))
            .ToList();

        foreach (var rev in dbReviews)
        {
            samples.Add(new SentimentInput
            {
                Label = rev.Rating >= 4,
                NormalizedText = NormalizeVietnamese(rev.Comment!)
            });
        }

        return samples;
    }

    [GeneratedRegex("\\s+")]
    private static partial Regex MultiSpaceRegex();

    private sealed class ChatIntentInput
    {
        public string Intent { get; set; } = string.Empty;
        public string NormalizedText { get; set; } = string.Empty;
    }

    private sealed class ChatIntentPrediction
    {
        [ColumnName("PredictedLabel")]
        public string PredictedIntent { get; set; } = string.Empty;
        public float[] Score { get; set; } = Array.Empty<float>();
    }

    private sealed class ServiceRecommendInput
    {
        public string Species { get; set; } = "All";
        public float WeightKg { get; set; }
        public float AgeMonths { get; set; }
        public string NormalizedNotes { get; set; } = string.Empty;
        public string CategorySlug { get; set; } = string.Empty;
    }

    private sealed class ServiceRecommendPrediction
    {
        [ColumnName("PredictedLabel")]
        public string PredictedCategorySlug { get; set; } = string.Empty;
        public float[] Score { get; set; } = Array.Empty<float>();
    }

    private sealed class SentimentInput
    {
        public bool Label { get; set; }
        public string NormalizedText { get; set; } = string.Empty;
    }

    private sealed class SentimentPrediction
    {
        [ColumnName("PredictedLabel")]
        public bool PredictedLabel { get; set; }
        public float Probability { get; set; }
        public float Score { get; set; }
    }
}
