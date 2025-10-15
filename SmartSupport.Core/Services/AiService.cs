// AiService.cs
using SmartSupport.Core.Entities;
using SmartSupport.Core.Interfaces;

namespace SmartSupport.Core.Services;
public class AiService : IAiService
{
    public Task<string> GenerateResponseAsync(string ticketText, Template? template = null)
    {
        // Заглушка для интеграции с реальным AI сервисом
        var responses = new[]
        {
            $"Здравствуйте! Понимаю вашу ситуацию. {(template != null ? "На основе анализа вашего запроса рекомендую следующее решение: " + template.Content.Substring(0, Math.Min(200, template.Content.Length)) + "..." : "Давайте разберем вашу проблему подробнее.")}",

            $"Добрый день! Спасибо за обращение. {(template != null ? "По вашему вопросу могу предложить такое решение: проверьте статус через личный кабинет и свяжитесь с нами для уточнения деталей." : "Пожалуйста, уточните детали вашей ситуации.")}",

            $"Здравствуйте! {(template != null ? "Для решения вашего вопроса рекомендую обратиться в службу поддержки по телефону 8-800-XXX-XXXX. Специалисты помогут вам в режиме реального времени." : "Мне нужна дополнительная информация для помощи.")}"
        };

        var randomResponse = responses[new Random().Next(responses.Length)];
        return Task.FromResult(randomResponse);
    }
}