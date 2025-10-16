using Microsoft.Extensions.Logging;
using SmartSupport.Core.Entities;
using SmartSupport.Core.Interfaces;
using System.Net.Http.Json;

namespace SmartSupport.Core.Services
{
    public class PythonAIService : IAISupportService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<PythonAIService> _logger;

        public PythonAIService(HttpClient httpClient, ILogger<PythonAIService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<AIResponse> ProcessQueryAsync(string userMessage)
        {
            try
            {
                _logger.LogInformation("🔍 Processing AI query: {UserMessage}", userMessage[..Math.Min(50, userMessage.Length)] + "...");

                var request = new { user_message = userMessage };

                _logger.LogInformation("🌐 Sending request to AI service: {Url}", _httpClient.BaseAddress + "/api/smart-support");

                var response = await _httpClient.PostAsJsonAsync("/api/smart-support", request);
                response.EnsureSuccessStatusCode();

                // 🔴 ДОБАВЬТЕ ЭТО ДЛЯ ДЕБАГА ДЕСЕРИАЛИЗАЦИИ:
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"🔍 [DEBUG] Raw JSON response: {responseContent}");

                var aiResponse = await response.Content.ReadFromJsonAsync<AIResponse>();

                _logger.LogInformation($"🔍 [DEBUG] After deserialization - LlmVariants count: {aiResponse?.LlmVariants?.Count ?? 0}");

                return aiResponse ?? throw new InvalidOperationException("AI response is null");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error calling AI service");
                throw;
            }
        }
    }
}