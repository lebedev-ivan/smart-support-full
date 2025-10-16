using SmartSupport.Core.Entities;

namespace SmartSupport.Core.Interfaces
{
    public interface IAISupportService
    {
        Task<AIResponse> ProcessQueryAsync(string userMessage);
    }
}