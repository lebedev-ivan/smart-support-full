using SmartSupport.Core.Entities;
using SmartSupport.Core.Interfaces;
using Microsoft.Extensions.Logging;

public class TicketService : ITicketService
{
    private readonly List<Ticket> _tickets = new();
    private readonly IClassificationService _classificationService;
    private readonly ITemplateService _templateService;
    private readonly IAISupportService _aiSupportService;
    private readonly ILogger<TicketService> _logger;

    public TicketService(
        IClassificationService classificationService,
        ITemplateService templateService,
        IAISupportService aiSupportService,
        ILogger<TicketService> logger)
    {
        _classificationService = classificationService;
        _templateService = templateService;
        _aiSupportService = aiSupportService;
        _logger = logger;

        InitializeSampleData();
    }

    private void InitializeSampleData()
    {
        var sampleTickets = new[]
        {
            new Ticket
            {
                Id = "REQ-2401",
                Text = "Здравствуйте, моя карта вдруг не работает при оплате в магазине — пишет отказ транзакции. Что делать?",
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            },
            new Ticket
            {
                Id = "REQ-2402",
                Text = "Я перевел деньги не на тот счёт, можно ли вернуть перевод? Это было сегодня утром.",
                CreatedAt = DateTime.UtcNow.AddHours(-2)
            },
            new Ticket
            {
                Id = "REQ-2403",
                Text = "Не могу войти в интернет-банк, не приходит код подтверждения по смс. Пробовал несколько раз.",
                CreatedAt = DateTime.UtcNow.AddHours(-3)
            }
        };

        _tickets.AddRange(sampleTickets);
    }

    public Task<List<Ticket>> GetTicketsAsync()
    {
        return Task.FromResult(_tickets);
    }

    public Task<Ticket?> GetTicketAsync(string id)
    {
        var ticket = _tickets.FirstOrDefault(t => t.Id == id);
        return Task.FromResult(ticket);
    }

    public Task<Ticket> CreateTicketAsync(string text)
    {
        var ticket = new Ticket
        {
            Id = $"REQ-{DateTime.UtcNow:yyMMdd-HHmmss}",
            Text = text,
            CreatedAt = DateTime.UtcNow,
            Messages = new List<Message>
            {
                new Message { Text = text, Type = "user" }
            }
        };

        _tickets.Add(ticket);
        return Task.FromResult(ticket);
    }

    public Task<Message> AddMessageAsync(string ticketId, string text, string type)
    {
        var ticket = _tickets.FirstOrDefault(t => t.Id == ticketId);
        if (ticket == null)
            throw new ArgumentException("Ticket not found");

        var message = new Message { Text = text, Type = type };
        ticket.Messages.Add(message);
        return Task.FromResult(message);
    }

    public async Task<AnalysisResult> AnalyzeTicketAsync(string ticketId)
    {
        _logger.LogInformation($"🔍 Starting analysis for ticket: {ticketId}");

        var ticket = _tickets.FirstOrDefault(t => t.Id == ticketId);
        if (ticket == null)
        {
            _logger.LogWarning($"❌ Ticket not found: {ticketId}");
            throw new ArgumentException("Ticket not found");
        }

        _logger.LogInformation($"🔍 Ticket text: {ticket.Text}");

        try
        {
            // 1. Используем Python AI для анализа
            _logger.LogInformation("🌐 Calling AI support service...");
            var aiAnalysis = await _aiSupportService.ProcessQueryAsync(ticket.Text);
            _logger.LogInformation($"✅ AI Analysis received - Category: {aiAnalysis.Category}, Score: {aiAnalysis.Score}");

            // 2. Локальная классификация
            _logger.LogInformation("🔍 Performing local classification...");
            var classification = await _classificationService.ClassifyAsync(ticket.Text);
            ticket.Classification = classification;
            _logger.LogInformation($"✅ Local classification - Category: {classification.Category}, Confidence: {classification.Confidence}");

            // 3. Берем AI ответ (сначала LLM, потом DB как fallback)
            string aiResponse = !string.IsNullOrEmpty(aiAnalysis.SuggestionLlm)
                ? aiAnalysis.SuggestionLlm
                : aiAnalysis.SuggestionDb ?? "Извините, не удалось сгенерировать ответ. Пожалуйста, обратитесь к оператору.";

            _logger.LogInformation($"✅ Final AI response length: {aiResponse?.Length ?? 0}");

            var result = new AnalysisResult
            {
                MatchScore = aiAnalysis.Similarity,
                BestTemplate = null,
                AiGeneratedResponse = aiResponse,
                Classification = classification,
                AIAnalysis = aiAnalysis
            };

            _logger.LogInformation($"✅ Analysis completed successfully for ticket: {ticketId}");

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"❌ Error during ticket analysis for {ticketId}");
            throw;
        }
    }
}