using SmartSupport.Core.Entities;

namespace SmartSupport.Core.Interfaces;
public interface ITicketService
{
    Task<List<Ticket>> GetTicketsAsync();
    Task<Ticket?> GetTicketAsync(string id);
    Task<Ticket> CreateTicketAsync(string text);
    Task<Message> AddMessageAsync(string ticketId, string text, string type);
    Task<AnalysisResult> AnalyzeTicketAsync(string ticketId);
}