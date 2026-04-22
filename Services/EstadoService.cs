using System.Text.Json;
using Secretaria.Api.Configuration;
using Secretaria.Api.Services.Interfaces;

namespace Secretaria.Api.Services;

public class EstadoService : IEstadoService
{
    private readonly string _dataDir;
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public EstadoService(AppSettings settings)
    {
        _dataDir = Path.IsPathRooted(settings.DataDirectory)
            ? settings.DataDirectory
            : Path.Combine(AppContext.BaseDirectory, settings.DataDirectory);

        Directory.CreateDirectory(_dataDir);
    }

    public List<string> GetEstadoIds()
        => Directory.GetFiles(_dataDir, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(n => n is not null)
            .Cast<string>()
            .ToList();

    public object? GetEstado(string id)
    {
        var path = FilePath(id);
        if (!File.Exists(path)) return null;
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<JsonElement>(json);
    }

    public void SaveEstado(string id, object estado)
    {
        var json = JsonSerializer.Serialize(estado, WriteOptions);
        File.WriteAllText(FilePath(id), json);
    }

    public void DeleteEstado(string id)
    {
        var path = FilePath(id);
        if (File.Exists(path)) File.Delete(path);
    }

    private string FilePath(string id) => Path.Combine(_dataDir, $"{id}.json");
}
