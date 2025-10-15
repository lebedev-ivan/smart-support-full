// ClassificationService.cs
using SmartSupport.Core.Entities;
using SmartSupport.Core.Interfaces;

namespace SmartSupport.Core.Services;
public class ClassificationService : IClassificationService
{
    private readonly Dictionary<string, string[]> _categoryPatterns = new()
    {
        ["Банковские карты"] = new[] { "карта", "карту", "картой", "пластиковая", "банковская", "транзакция", "оплата", "банкомат" },
        ["Платежи"] = new[] { "перевод", "платеж", "оплатить", "деньги", "счет", "реквизиты", "комиссия" },
        ["Кредиты"] = new[] { "кредит", "заем", "ипотека", "процент", "погашение", "задолженность", "реструктуризация" },
        ["Интернет-банк"] = new[] { "интернет", "банк", "вход", "пароль", "логин", "смс", "код", "приложение" }
    };

    private readonly Dictionary<string, string[]> _subcategoryPatterns = new()
    {
        ["Блокировка"] = new[] { "блокировка", "заблокирована", "не работает", "отказ", "отклонена" },
        ["Эмиссия"] = new[] { "выпуск", "заказ", "получить", "новая", "дополнительная" },
        ["Ошибочный перевод"] = new[] { "ошибка", "не тот", "вернуть", "отменить", "неправильно" },
        ["Комиссии"] = new[] { "комиссия", "процент", "стоимость", "плата" },
        ["Платежи"] = new[] { "платеж", "взнос", "оплата", "просрочка" },
        ["Доступ"] = new[] { "вход", "пароль", "логин", "доступ", "авторизация" }
    };

    public Task<Classification> ClassifyAsync(string text)
    {
        var lowerText = text.ToLowerInvariant();

        // Определение основной категории
        var category = _categoryPatterns
            .OrderByDescending(x => x.Value.Count(keyword => lowerText.Contains(keyword)))
            .FirstOrDefault();

        // Определение подкатегории
        var subcategory = _subcategoryPatterns
            .OrderByDescending(x => x.Value.Count(keyword => lowerText.Contains(keyword)))
            .FirstOrDefault();

        var confidence = CalculateConfidence(lowerText, category.Value);

        return Task.FromResult(new Classification
        {
            Category = category.Key ?? "Другое",
            Subcategory = subcategory.Key ?? "Общие вопросы",
            Confidence = confidence
        });
    }

    private double CalculateConfidence(string text, string[] keywords)
    {
        var matches = keywords.Count(keyword => text.Contains(keyword));
        return Math.Min(1.0, matches / (double)keywords.Length);
    }
}