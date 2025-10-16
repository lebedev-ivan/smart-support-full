using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SmartSupport.Core.Interfaces;
using SmartSupport.Core.Entities;

namespace SmartSupport.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SupportController : ControllerBase
    {
        private readonly IAISupportService _aiService;
        private readonly ILogger<SupportController> _logger;

        public SupportController(IAISupportService aiService, ILogger<SupportController> logger)
        {
            _aiService = aiService;
            _logger = logger;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> AskQuestion([FromBody] AskQuestionRequest request)
        {
            try
            {
                var aiResponse = await _aiService.ProcessQueryAsync(request.Question);

                // Используем поля из ответа
                return Ok(new { success = true, data = aiResponse });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing support query");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        private string FormatThreeAnswers(AIResponse aiAnalysis)
        {
            return $"💡 **Вот несколько вариантов ответа:**\n\n" +
                   $"**1. 📚 Из базы знаний:**\n{aiAnalysis.SuggestionDb}\n\n" +
                   $"**2. 🚀 AI улучшенный ответ:**\n{aiAnalysis.SuggestionLlm}\n\n" +
                   $"**3. 🤖 AI сгенерированный ответ:**\n{aiAnalysis.SuggestionLlm}\n\n" +
                   $"Выберите наиболее подходящий вариант!";
        }
    }

    public class AskQuestionRequest
    {
        public string Question { get; set; } = string.Empty;
    }

    public class SupportResponse
    {
        public string Question { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Subcategory { get; set; } = string.Empty;
        public double Confidence { get; set; }
        public List<AnswerVariant> AllAnswers { get; set; } = new();
    }

    public class AnswerVariant
    {
        public string Type { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public double Score { get; set; }
        public string Source { get; set; } = string.Empty;
    }

    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }
    }
}
