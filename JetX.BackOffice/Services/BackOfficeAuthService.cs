using JetX.Infrastructure.Models;
using Microsoft.Extensions.Configuration;
using Supabase;

namespace JetX.BackOffice.Services;

public class BackOfficeAuthService
{
    private readonly Client _supabase;

    public bool IsAuthenticated { get; private set; }
    public string? AdminEmail { get; private set; }
    public string? AdminName { get; private set; }

    public event Action? OnAuthStateChanged;

    public BackOfficeAuthService(IConfiguration configuration)
    {
        var url = configuration["SupabaseSettings:Url"]
            ?? throw new ArgumentNullException("SupabaseSettings:Url no configurado.");
        var key = configuration["SupabaseSettings:AnonKey"]
            ?? throw new ArgumentNullException("SupabaseSettings:AnonKey no configurado.");

        _supabase = new Client(url, key, new SupabaseOptions { AutoConnectRealtime = false });
    }

    public async Task<(bool Success, string ErrorMessage)> LoginAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return (false, "Ingresa tu correo y contraseña operativos.");

        try
        {
            await _supabase.InitializeAsync();

            var session = await _supabase.Auth.SignIn(email.Trim(), password.Trim());
            if (session?.User == null || !Guid.TryParse(session.User.Id, out var userId))
                return (false, "Credenciales inválidas.");

            // Verificar que el usuario tenga rol de Administrador en public.profiles
            var profile = await _supabase.From<ProfileModel>()
                .Where(p => p.Id == userId)
                .Single();

            if (profile == null || !string.Equals(profile.Rol, "Administrador", StringComparison.OrdinalIgnoreCase))
            {
                await _supabase.Auth.SignOut();
                return (false, "Acceso denegado: esta cuenta no tiene privilegios de Administrador.");
            }

            IsAuthenticated = true;
            AdminEmail = profile.Email;
            AdminName = $"{profile.FirstName} {profile.LastName}".Trim();
            OnAuthStateChanged?.Invoke();

            return (true, string.Empty);
        }
        catch (Exception)
        {
            return (false, "No se pudo autenticar. Verifica tus credenciales o conexión con Supabase.");
        }
    }

    public async Task LogoutAsync()
    {
        try
        {
            await _supabase.Auth.SignOut();
        }
        catch { /* Ignorar errores de red al cerrar sesión */ }
        finally
        {
            IsAuthenticated = false;
            AdminEmail = null;
            AdminName = null;
            OnAuthStateChanged?.Invoke();
        }
    }
}