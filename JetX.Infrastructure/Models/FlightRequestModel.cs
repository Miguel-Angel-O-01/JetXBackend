using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace JetX.Infrastructure.Models;

[Table("flight_requests")]
public class FlightRequestModel : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("usuario_id")]
    public Guid UsuarioId { get; set; }

    [Column("origen_codigo")]
    public string OrigenCodigo { get; set; } = string.Empty;

    [Column("destino_codigo")]
    public string DestinoCodigo { get; set; } = string.Empty;

    [Column("fecha_solicitada")]
    public DateTime FechaSolicitada { get; set; }

    [Column("pasajeros")]
    public int Pasajeros { get; set; }

    [Column("estado")]
    public string Estado { get; set; } = "Confirmado";

    [Column("monto_total_usd")]
    public decimal? MontoTotalUsd { get; set; }

    [Column("aeronave_modelo")]
    public string? AeronaveModelo { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }
}