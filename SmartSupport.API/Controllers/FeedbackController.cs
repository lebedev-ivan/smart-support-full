// Controllers/FeedbackController.cs
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace SmartSupport.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FeedbackController : ControllerBase
    {
        private readonly ILogger<FeedbackController> _logger;
        private const string FeedbackLog = "feedback_log.jsonl";

        public FeedbackController(ILogger<FeedbackController> logger)
        {
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> SubmitFeedback([FromBody] FeedbackRequest request)
        {
            try
            {
                _logger.LogInformation("📥 Received feedback: IsHelpful={IsHelpful}, SourceRow={SourceRow}",
                    request.IsHelpful, request.SourceRow);

                // Подготавливаем запись
                var logEntry = new
                {
                    timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                    user_message = request.UserMessage,
                    selected_answer = request.SelectedAnswer,
                    answer_text = request.AnswerText,
                    is_helpful = request.IsHelpful,
                    source_row = request.SourceRow,
                    similarity = request.Similarity
                };

                // Сохраняем в файл (для будущего дообучения)
                var logLine = JsonSerializer.Serialize(logEntry, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                await System.IO.File.AppendAllTextAsync(FeedbackLog, logLine + Environment.NewLine);

                _logger.LogInformation("✅ Feedback saved successfully: {LogLine}", logLine);

                return Ok(new
                {
                    status = "ok",
                    message = "Обратная связь сохранена. Спасибо!"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error saving feedback");
                return StatusCode(500, new
                {
                    status = "error",
                    message = "Не удалось сохранить обратную связь"
                });
            }
        }
    }

    public class FeedbackRequest
    {
        public string UserMessage { get; set; } = string.Empty;
        public string SelectedAnswer { get; set; } = string.Empty;
        public string AnswerText { get; set; } = string.Empty;
        public bool IsHelpful { get; set; }
        public int? SourceRow { get; set; }
        public double Similarity { get; set; }
    }
}