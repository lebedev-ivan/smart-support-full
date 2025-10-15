using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartSupport.Core.Interfaces;

namespace SmartSupport.Core.Services
{
    public class PythonAIService : IAISupportService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<PythonAIService> _logger;
        private readonly string _aiServiceUrl;

        public PythonAIService(HttpClient httpClient, IConfiguration configuration, ILogger<PythonAIService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;

            // Используем имя сервиса из docker-compose
            _aiServiceUrl = "http://ai-service:8000";
            _httpClient.BaseAddress = new Uri(_aiServiceUrl);
            _httpClient.Timeout = TimeSpan.FromSeconds(30);

            _logger.LogInformation($"🔧 PythonAIService initialized with URL: {_aiServiceUrl}");
        }

        public async Task<AIResponse> ProcessQueryAsync(string userMessage)
        {
            _logger.LogInformation($"🔍 Processing AI query: {userMessage.Substring(0, Math.Min(50, userMessage.Length))}...");

            try
            {
                var request = new { user_message = userMessage };
                var json = JsonSerializer.Serialize(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                _logger.LogInformation($"🌐 Sending request to AI service: {_aiServiceUrl}/api/smart-support");

                var response = await _httpClient.PostAsync("/api/smart-support", content);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"❌ AI service returned error: {response.StatusCode} - {errorContent}");
                    throw new HttpRequestException($"HTTP {response.StatusCode}: {errorContent}");
                }

                var responseJson = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"✅ RAW AI Response: {responseJson}");

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };

                var result = JsonSerializer.Deserialize<AIResponse>(responseJson, options);

                if (result == null)
                {
                    _logger.LogError("❌ AI service returned null or invalid response");
                    throw new Exception("Пустой ответ от AI сервиса");
                }

                _logger.LogInformation($"✅ AI Analysis completed - Category: {result.Category}, Similarity: {result.Similarity}, Mode: {result.Mode}");

                return result;
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError($"⏰ AI service timeout after {_httpClient.Timeout.TotalSeconds}s");
                return CreateFallbackResponse("Таймаут подключения к AI сервису");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError($"🌐 Network error connecting to AI service: {ex.Message}");
                return CreateFallbackResponse($"Ошибка сети: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ Unexpected error in AI service: {ex.Message}");
                return CreateFallbackResponse($"Неожиданная ошибка: {ex.Message}");
            }
        }

        private AIResponse CreateFallbackResponse(string errorMessage)
        {
            return new AIResponse
            {
                Category = "Ошибка",
                Subcategory = "Сеть",
                SuggestionLlm = $"Временная недоступность AI сервиса. {errorMessage}. Пожалуйста, попробуйте позже или обратитесь к оператору.",
                Mode = "fallback",
                Score = 0,
                Similarity = 0
            };
        }
    }
}