using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace JetX.Infrastructure.Models;

[Table("profiles")]
public class ProfileModel : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("nombre")]
    public string FirstName { get; set; } = string.Empty;

    [Column("apellido")]
    public string LastName { get; set; } = string.Empty;

    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Column("telefono")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Column("country")]
    public string Country { get; set; } = string.Empty;

    [Column("city")]
    public string City { get; set; } = string.Empty;

    [Column("passport_number")]
    public string PassportNumber { get; set; } = string.Empty;

    [Column("rol")]
    public string Rol { get; set; } = "Cliente";

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }
}