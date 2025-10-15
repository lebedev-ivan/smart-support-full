using SmartSupport.Core.Entities;

namespace SmartSupport.Core.Interfaces;
public interface IAiService
{
    Task<string> GenerateResponseAsync(string ticketText, Template? template = null);
}