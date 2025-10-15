using SmartSupport.Core.Entities;

namespace SmartSupport.Core.Interfaces;
public interface ITemplateService
{
    Task<List<Template>> GetTemplatesAsync();
    Task<Template?> FindBestTemplateAsync(string text, string category);
    Task<double> CalculateMatchScoreAsync(string ticketText, Template template);
}