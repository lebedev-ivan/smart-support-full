using SmartSupport.Core.Entities;
using SmartSupport.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace SmartSupport.Core.Services;

public class TicketService : ITicketService
{
    // СТАТИЧЕСКАЯ коллекция для сохранения тикетов между запросами
    private static readonly List<Ticket> _tickets = new();
    private static bool _isInitialized = false;
    private static readonly object _lock = new object();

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

        // Инициализируем только один раз
        lock (_lock)
        {
            if (!_isInitialized)
            {
                InitializeSampleData();
                _isInitialized = true;
            }
        }
    }

    private void InitializeSampleData()
    {
        var sampleTickets = new[]
        {
            new Ticket
            {
                Id = "REQ-2401",
                Text = "Здравствуйте, моя карта вдруг не работает при оплате в магазине — пишет отказ транзакции. Что делать?",
                CreatedAt = DateTime.UtcNow.AddHours(-1),
                Messages = new List<Message>
                {
                    new Message { Text = "Здравствуйте, моя карта вдруг не работает при оплате в магазине — пишет отказ транзакции. Что делать?", Type = "user" }
                }
            },
            new Ticket
            {
                Id = "REQ-2402",
                Text = "Я перевел деньги не на тот счёт, можно ли вернуть перевод? Это было сегодня утром.",
                CreatedAt = DateTime.UtcNow.AddHours(-2),
                Messages = new List<Message>
                {
                    new Message { Text = "Я перевел деньги не на тот счёт, можно ли вернуть перевод? Это было сегодня утром.", Type = "user" }
                }
            },
            new Ticket
            {
                Id = "REQ-2403",
                Text = "Не могу войти в интернет-банк, не приходит код подтверждения по смс. Пробовал несколько раз.",
                CreatedAt = DateTime.UtcNow.AddHours(-3),
                Messages = new List<Message>
                {
                    new Message { Text = "Не могу войти в интернет-банк, не приходит код подтверждения по смс. Пробовал несколько раз.", Type = "user" }
                }
            }
        };

        _tickets.AddRange(sampleTickets);
        _logger.LogInformation($"✅ Initialized with {_tickets.Count} sample tickets");
    }

    public Task<List<Ticket>> GetTicketsAsync()
    {
        _logger.LogInformation($"📋 Returning {_tickets.Count} tickets");
        return Task.FromResult(_tickets);
    }

    public Task<Ticket?> GetTicketAsync(string id)
    {
        var ticket = _tickets.FirstOrDefault(t => t.Id == id);
        _logger.LogInformation($"🔍 Looking for ticket: {id}, Found: {ticket != null}, Total tickets: {_tickets.Count}");
        return Task.FromResult(ticket);
    }

    public Task<Ticket> CreateTicketAsync(string text)
    {
        var ticketId = $"REQ-{DateTime.UtcNow:yyMMdd-HHmmss}";
        _logger.LogInformation($"🆕 Creating new ticket: {ticketId}");

        var ticket = new Ticket
        {
            Id = ticketId,
            Text = text,
            CreatedAt = DateTime.UtcNow,
            Messages = new List<Message>
            {
                new Message { Text = text, Type = "user", Timestamp = DateTime.UtcNow }
            }
        };

        _tickets.Add(ticket);
        _logger.LogInformation($"✅ Ticket created: {ticketId}, Total tickets: {_tickets.Count}");

        return Task.FromResult(ticket);
    }

    // Остальные методы без изменений...
    public Task<Message> AddMessageAsync(string ticketId, string text, string type)
    {
        var ticket = _tickets.FirstOrDefault(t => t.Id == ticketId);
        if (ticket == null)
        {
            _logger.LogWarning($"❌ Ticket not found for adding message: {ticketId}");
            throw new ArgumentException("Ticket not found");
        }

        var message = new Message { Text = text, Type = type, Timestamp = DateTime.UtcNow };
        ticket.Messages.Add(message);

        _logger.LogInformation($"💬 Added {type} message to ticket: {ticketId}");
        return Task.FromResult(message);
    }

    public async Task<AnalysisResult> AnalyzeTicketAsync(string ticketId)
    {
        _logger.LogInformation($"🔍 Starting analysis for ticket: {ticketId}");

        var ticket = _tickets.FirstOrDefault(t => t.Id == ticketId);
        if (ticket == null)
        {
            _logger.LogWarning($"❌ Ticket not found: {ticketId}");
            throw new ArgumentException($"Ticket not found: {ticketId}");
        }

        _logger.LogInformation($"🔍 Ticket text: {ticket.Text}");

        try
        {
            // 1. Используем Python AI для анализа
            _logger.LogInformation("🌐 Calling AI support service...");
            var aiAnalysis = await _aiSupportService.ProcessQueryAsync(ticket.Text);

            // 🔴 ДОБАВЬТЕ ЭТО ЛОГИРОВАНИЕ ДЛЯ ДЕБАГА:
            _logger.LogInformation($"🔍 [DEBUG] AI Analysis object: {System.Text.Json.JsonSerializer.Serialize(aiAnalysis, new System.Text.Json.JsonSerializerOptions { WriteIndented = true })}");
            _logger.LogInformation($"🔍 [DEBUG] LlmVariants count: {aiAnalysis.LlmVariants?.Count ?? 0}");
            if (aiAnalysis.LlmVariants?.Count > 0)
            {
                _logger.LogInformation($"🔍 [DEBUG] First LlmVariant: {System.Text.Json.JsonSerializer.Serialize(aiAnalysis.LlmVariants[0])}");
            }

            _logger.LogInformation($"✅ AI Analysis received - Category: {aiAnalysis.Category}, Score: {aiAnalysis.Score}");

            // 2. Локальная классификация - ТОЛЬКО ДЛЯ ИНФОРМАЦИИ
            _logger.LogInformation("🔍 Performing local classification...");
            var localClassification = await _classificationService.ClassifyAsync(ticket.Text);
            _logger.LogInformation($"✅ Local classification - Category: {localClassification.Category}, Confidence: {localClassification.Confidence}");

            // 3. Берем AI ответ
            string aiResponse = !string.IsNullOrEmpty(aiAnalysis.SuggestionLlm)
                ? aiAnalysis.SuggestionLlm
                : aiAnalysis.SuggestionDb ?? "Извините, не удалось сгенерировать ответ. Пожалуйста, обратитесь к оператору.";

            _logger.LogInformation($"✅ Final AI response length: {aiResponse?.Length ?? 0}");

            // СОЗДАЕМ Classification с правильными категориями от AI
            var correctClassification = new Classification
            {
                Category = aiAnalysis.Category,
                Subcategory = aiAnalysis.Subcategory,
                Confidence = aiAnalysis.Similarity
            };

            var result = new AnalysisResult
            {
                MatchScore = aiAnalysis.Similarity,
                BestTemplate = null,
                AiGeneratedResponse = aiResponse,
                Classification = correctClassification,
                AIAnalysis = aiAnalysis
            };

            // Сохраняем правильные категории в тикет
            ticket.Classification = correctClassification;

            _logger.LogInformation($"✅ Analysis completed successfully for ticket: {ticketId}");
            _logger.LogInformation($"✅ Final categories - Category: {result.Classification.Category}, Subcategory: {result.Classification.Subcategory}");

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"❌ Error during ticket analysis for {ticketId}");
            throw;
        }
    }
}