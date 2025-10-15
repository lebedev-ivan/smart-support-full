using System.Text.Json.Serialization;

namespace SmartSupport.Core.Interfaces
{
    public interface IAISupportService
    {
        Task<AIResponse> ProcessQueryAsync(string userMessage);
    }

    public class AIResponse
    {
        public string Category { get; set; } = string.Empty;
        public string Subcategory { get; set; } = string.Empty;

        [JsonPropertyName("suggestion_db")]
        public string SuggestionDb { get; set; } = string.Empty;

        [JsonPropertyName("suggestion_llm")]
        public string SuggestionLlm { get; set; } = string.Empty;

        public int SourceRow { get; set; }
        public double Similarity { get; set; }
        public string Mode { get; set; } = string.Empty;
        public double Score { get; set; }
    }
}