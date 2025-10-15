using SmartSupport.Core.Interfaces;

namespace SmartSupport.Core.Entities
{
    public class AnalysisResult
    {
        public double MatchScore { get; set; }
        public Template? BestTemplate { get; set; }
        public string? AiGeneratedResponse { get; set; }
        public Classification Classification { get; set; } = new();

        // Добавьте AI-результат
        public AIResponse? AIAnalysis { get; set; }
    }
}