using EventosPeruIA.CORE.Core.Entities;
using EventosPeruIA.CORE.Core.Interfaces;
using EventosPeruIA.CORE.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventosPeruIA.CORE.Infrastructure.Repositories;

public sealed class RecommendationRepository(PostgresContext context) : IRecommendationRepository
{
    // eventos_embeddings guarda el historial (varias filas por evento) aunque EF lo modela como 1 a 1.
    // Incluirlo con Include repetía el evento una vez por cada fila; por eso se carga aparte, solo el vigente.
    public async Task<Usuarios?> GetUserWithSignalsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Usuarios
            .Include(user => user.UsuarioIntereses)
            .ThenInclude(interest => interest.Categoria)
            .Include(user => user.UsuarioEventoInteraccion)
            .ThenInclude(interaction => interaction.Evento)
            .AsNoTracking()
            .AsSplitQuery()
            .SingleOrDefaultAsync(user => user.UsuarioId == userId, cancellationToken);
        if (user is null) return null;

        var eventos = user.UsuarioEventoInteraccion
            .Where(interaction => interaction.Evento is not null)
            .Select(interaction => interaction.Evento!)
            .ToList();
        await AttachCurrentEmbeddingsAsync(eventos, cancellationToken);
        return user;
    }

    public async Task<IReadOnlyCollection<Eventos>> GetAvailableEventsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var eventos = await context.Eventos
            .Include(evento => evento.Categoria)
            .Include(evento => evento.Entradas)
            .AsNoTracking()
            .AsSplitQuery()
            .Where(evento =>
                evento.Estado == "Publicado" &&
                evento.EstadoModeracion == "Aprobado" &&
                evento.FechaInicio > now &&
                evento.Entradas.Count(ticket => ticket.Estado != "Anulada") < evento.Aforo)
            .ToListAsync(cancellationToken);

        // Defensa extra: un evento aparece una sola vez.
        eventos = eventos.DistinctBy(evento => evento.EventoId).ToList();
        await AttachCurrentEmbeddingsAsync(eventos, cancellationToken);
        return eventos;
    }

    private async Task AttachCurrentEmbeddingsAsync(IReadOnlyCollection<Eventos> eventos, CancellationToken cancellationToken)
    {
        if (eventos.Count == 0) return;
        var ids = eventos.Select(evento => evento.EventoId).Distinct().ToArray();
        var vigentes = await context.EventosEmbeddings
            .AsNoTracking()
            .Where(embedding => ids.Contains(embedding.EventoId) && embedding.Vigente)
            .ToListAsync(cancellationToken);
        var porEvento = vigentes
            .GroupBy(embedding => embedding.EventoId)
            .ToDictionary(group => group.Key, group => group.First());
        foreach (var evento in eventos)
            evento.EventosEmbeddings = porEvento.GetValueOrDefault(evento.EventoId);
    }
}
