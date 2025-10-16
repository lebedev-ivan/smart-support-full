using System.Text.Json.Serialization;

namespace SmartSupport.Core.Entities
{
    public class AIResponse
    {
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("subcategory")]
        public string Subcategory { get; set; } = string.Empty;

        [JsonPropertyName("suggestion_db")]
        public string? SuggestionDb { get; set; }

        [JsonPropertyName("suggestion_llm")]
        public string? SuggestionLlm { get; set; }

        [JsonPropertyName("source_row")]
        public int SourceRow { get; set; }

        [JsonPropertyName("similarity")]
        public double Similarity { get; set; }

        [JsonPropertyName("mode")]
        public string Mode { get; set; } = string.Empty;

        [JsonPropertyName("score")]
        public double Score { get; set; }

        [JsonPropertyName("top_results")]
        public List<DBResult> TopResults { get; set; } = new();

        // 🔴 ИСПРАВЬТЕ ЭТО ПОЛЕ - добавьте JsonPropertyName
        [JsonPropertyName("llm_variants")]
        public List<LLMVariant> LlmVariants { get; set; } = new();
    }

    public class DBResult
    {
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("subcategory")]
        public string Subcategory { get; set; } = string.Empty;

        [JsonPropertyName("suggestion_db")]
        public string SuggestionDb { get; set; } = string.Empty;

        [JsonPropertyName("source_row")]
        public int SourceRow { get; set; }

        [JsonPropertyName("similarity")]
        public double Similarity { get; set; }
    }

    public class LLMVariant
    {
        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;

        [JsonPropertyName("based_on_db_index")]
        public int BasedOnDbIndex { get; set; }

        [JsonPropertyName("similarity")]
        public double Similarity { get; set; }
    }
}