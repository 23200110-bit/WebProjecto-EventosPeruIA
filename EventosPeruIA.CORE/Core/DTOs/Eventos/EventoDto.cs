using System.ComponentModel.DataAnnotations;

namespace EventosPeruIA.CORE.Core.DTOs.Eventos
{
    public class CategoriaResumenDto
    {
        public int CategoriaId { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class EventoDto
    {
        public int EventoId { get; set; }
        public int OrganizadorId { get; set; }
        public CategoriaResumenDto Categoria { get; set; } = new CategoriaResumenDto();
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public string Direccion { get; set; } = string.Empty;
        public string Ciudad { get; set; } = string.Empty;
        public decimal? Latitud { get; set; }
        public decimal? Longitud { get; set; }
        public int Aforo { get; set; }
        public decimal Precio { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string EstadoModeracion { get; set; } = string.Empty;
        public string? ImagenUrl { get; set; }
        public string? NombreLugar { get; set; }
    }

    public class EventoDetalleDto : EventoDto
    {
        public int TicketsVendidos { get; set; }
        /// <summary>Suma de lo pagado por las entradas vigentes; no cambia si luego se edita el precio.</summary>
        public decimal IngresosTotales { get; set; }
        public int CuposDisponibles { get; set; }
        public bool Agotado { get; set; }
        public long? VersionFila { get; set; }
        /// <summary>Motivo dado por el administrador si el evento fue rechazado, suspendido o retirado.</summary>
        public string? MotivoModeracion { get; set; }
    }

    public class EventoFiltroQueryDto
    {
        public int? CategoriaId { get; set; }
        public string? Ubicacion { get; set; }
        public DateTime? Fecha { get; set; }
    }

    public class EventoCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "La categoría es obligatoria.")]
        public int CategoriaId { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        public string Descripcion { get; set; } = string.Empty;

        public DateTimeOffset FechaInicio { get; set; }
        public DateTimeOffset? FechaFin { get; set; }

        [Required(ErrorMessage = "La dirección es obligatoria.")]
        [StringLength(250, ErrorMessage = "La dirección no puede superar los 250 caracteres.")]
        public string Direccion { get; set; } = string.Empty;

        [Required(ErrorMessage = "La ciudad es obligatoria.")]
        [StringLength(100, ErrorMessage = "La ciudad no puede superar los 100 caracteres.")]
        public string Ciudad { get; set; } = string.Empty;

        [Range(-90.0, 90.0, ErrorMessage = "La latitud debe estar entre -90 y 90.")]
        public decimal? Latitud { get; set; }

        [Range(-180.0, 180.0, ErrorMessage = "La longitud debe estar entre -180 y 180.")]
        public decimal? Longitud { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El aforo debe ser un número entero mayor que cero.")]
        public int Aforo { get; set; }

        [Range(0.0, 99999999.99, ErrorMessage = "El precio no puede ser negativo.")]
        public decimal Precio { get; set; }

        public bool Publicar { get; set; }
        public string? ImagenUrl { get; set; }
        public string? NombreLugar { get; set; }
    }

    public class EventoUpdateDto : EventoCreateDto
    {
        public int EventoId { get; set; }
        public long? VersionFila { get; set; }
    }

    public class EventoCancelDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El motivo de cancelación es obligatorio.")]
        public int MotivoCancelacionId { get; set; }

        public string DescripcionAdicional { get; set; } = string.Empty;
    }

    public class EventoPatchDto
    {
        public string? ImagenUrl { get; set; }
        public string? NombreLugar { get; set; }

        [StringLength(150)]
        public string? Nombre { get; set; }
        public string? Descripcion { get; set; }

        [StringLength(100)]
        public string? Ciudad { get; set; }

        [Range(-90.0, 90.0)]
        public decimal? Latitud { get; set; }

        [Range(-180.0, 180.0)]
        public decimal? Longitud { get; set; }

        [Range(0.0, 99999999.99)]
        public decimal? Precio { get; set; }

        [Range(1, short.MaxValue)]
        public short? MaxEntradasPorCompra { get; set; }
        public bool? EsGratuito { get; set; }
    }
}