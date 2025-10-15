// TemplateService.cs
using SmartSupport.Core.Entities;
using SmartSupport.Core.Interfaces;

namespace SmartSupport.Core.Services;
public class TemplateService : ITemplateService
{
    private readonly List<Template> _templates = new()
    {
        new Template {
            Id = 1,
            Category = "Банковские карты",
            Subcategory = "Блокировка",
            Title = "Как разблокировать карту",
            Content = "Здравствуйте! Для разблокировки карты клиенту необходимо обратиться в ближайший офис банка с паспортом. Альтернативно можно позвонить на горячую линию 8-800-XXX-XXXX и подтвердить личность через SMS-код.",
            Keywords = new[] { "карта", "блокировка", "разблокировать", "не работает", "отказ", "транзакция" }
        },
        // ... другие шаблоны из вашего фронтенда
    };

    public Task<List<Template>> GetTemplatesAsync() => Task.FromResult(_templates);

    public async Task<Template?> FindBestTemplateAsync(string text, string category)
    {
        var relevantTemplates = _templates
            .Where(t => t.Category == category)
            .ToList();

        if (!relevantTemplates.Any())
            return null;

        var scoredTemplates = new List<(Template Template, double Score)>();

        foreach (var template in relevantTemplates)
        {
            var score = await CalculateMatchScoreAsync(text, template);
            scoredTemplates.Add((template, score));
        }

        return scoredTemplates
            .OrderByDescending(x => x.Score)
            .FirstOrDefault().Template;
    }

    public Task<double> CalculateMatchScoreAsync(string ticketText, Template template)
    {
        var ticketWords = ticketText.ToLowerInvariant()
            .Split(' ', '.', ',', '!', '?')
            .Where(word => word.Length > 2)
            .ToArray();

        var keywordMatches = template.Keywords
            .Count(keyword => ticketWords.Any(word => word.Contains(keyword.ToLowerInvariant())));

        var baseScore = 0.4;
        var matchBonus = Math.Min(0.5, (keywordMatches / (double)ticketWords.Length) * 0.6);

        return Task.FromResult(Math.Min(0.98, baseScore + matchBonus));
    }
}