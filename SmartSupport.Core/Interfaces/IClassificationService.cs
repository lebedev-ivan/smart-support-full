using SmartSupport.Core.Entities;

namespace SmartSupport.Core.Interfaces;
public interface IClassificationService
{
    Task<Classification> ClassifyAsync(string text);
}