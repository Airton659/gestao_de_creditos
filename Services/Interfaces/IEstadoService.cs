namespace Secretaria.Api.Services.Interfaces;

public interface IEstadoService
{
    List<string> GetEstadoIds();
    object? GetEstado(string id);
    void SaveEstado(string id, object estado);
    void DeleteEstado(string id);
}
