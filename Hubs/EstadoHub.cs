using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Secretaria.Api.Hubs;

/// <summary>
/// Hub SignalR para notificações em tempo real de mudanças de estado por curso.
/// Clientes entram no grupo do curso (ex: "2_15") e recebem eventos quando
/// outro usuário confirma ou altera um período.
/// </summary>
[Authorize]
public class EstadoHub : Hub
{
    public async Task JoinCurso(string codigo)
        => await Groups.AddToGroupAsync(Context.ConnectionId, codigo);

    public async Task LeaveCurso(string codigo)
        => await Groups.RemoveFromGroupAsync(Context.ConnectionId, codigo);
}
