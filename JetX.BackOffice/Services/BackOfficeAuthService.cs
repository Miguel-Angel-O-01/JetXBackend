using System.Security.Claims;
using JetX.Infrastructure.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Supabase;

namespace JetX.BackOffice.Services;

public class BackOfficeAuthService
{
    private readonly Client _supabase;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AuthenticationStateProvider? _authStateProvider;

    public bool IsAuthenticated { get; private set; }
    public string? AdminEmail { get; private set; }
    public string? AdminName { get; private set; }

    public event Action? OnAuthStateChanged;

    public BackOfficeAuthService(
        IConfiguration configuration,
        IHttpContextAccessor httpContextAccessor,
        AuthenticationStateProvider? authStateProvider = null)
    {
        _httpContextAccessor = httpContextAccessor;
        _authStateProvider = authStateProvider;

        var url = configuration["SupabaseSettings:Url"]
            ?? throw new ArgumentNullException("SupabaseSettings:Url is not configured.");
        var key = configuration["SupabaseSettings:AnonKey"]
            ?? throw new ArgumentNullException("SupabaseSettings:AnonKey is not configured.");

        _supabase = new Client(url, key, new SupabaseOptions { AutoConnectRealtime = false });
    }

    public async Task RestoreSessionAsync()
    {
        if (IsAuthenticated || _authStateProvider == null)
            return;

        var authState = await _authStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated == true)
        {
            IsAuthenticated = true;
            AdminEmail = user.FindFirst(ClaimTypes.Email)?.Value ?? user.Identity.Name;
            AdminName = user.FindFirst(ClaimTypes.Name)?.Value ?? AdminEmail;
            OnAuthStateChanged?.Invoke();
        }
    }

    public async Task<(bool Success, string ErrorMessage)> LoginAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return (false, "Ingresa tu correo y contraseña operativos.");

        const int maxAttempts = 2;

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await _supabase.InitializeAsync();

                var session = await _supabase.Auth.SignIn(email.Trim(), password.Trim());
                if (session?.User == null || !Guid.TryParse(session.User.Id, out var userId))
                    return (false, "Credenciales inválidas.");

                // Verify that the user has the Administrator role in public.profiles
                var profile = await _supabase.From<ProfileModel>()
                    .Where(p => p.Id == userId)
                    .Single();

                if (profile == null || !string.Equals(profile.Rol, "Administrador", StringComparison.OrdinalIgnoreCase))
                {
                    await _supabase.Auth.SignOut();
                    return (false, "Acceso denegado: esta cuenta no tiene privilegios de Administrador.");
                }

                var fullName = $"{profile.FirstName} {profile.LastName}".Trim();
                var displayName = string.IsNullOrWhiteSpace(fullName) ? profile.Email : fullName;

                await SignInCookieAsync(profile.Email, displayName);

                IsAuthenticated = true;
                AdminEmail = profile.Email;
                AdminName = displayName;
                OnAuthStateChanged?.Invoke();

                return (true, string.Empty);
            }
            catch (HttpRequestException) when (attempt < maxAttempts)
            {
                // Retry after a short delay during Render cold start
                await Task.Delay(1200);
            }
            catch (TaskCanceledException) when (attempt < maxAttempts)
            {
                // Retry after a short delay if initial request timed out
                await Task.Delay(1200);
            }
            catch (HttpRequestException)
            {
                return (false, "El servicio está despertando o hubo un problema de red con Supabase. Intenta nuevamente.");
            }
            catch (TaskCanceledException)
            {
                return (false, "La conexión con Supabase tardó demasiado al iniciar. Intenta de nuevo.");
            }
            catch (Exception)
            {
                return (false, "No se pudo autenticar. Verifica tus credenciales o conexión con Supabase.");
            }
        }

        return (false, "No se pudo autenticar. Intenta nuevamente.");
    }

    public async Task LogoutAsync()
    {
        try
        {
            await _supabase.Auth.SignOut();
        }
        catch
        {
            // Ignore network errors when signing out from Supabase
        }

        try
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null && !httpContext.Response.HasStarted)
            {
                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        }
        catch
        {
            // Ignore if the response has already started
        }
        finally
        {
            IsAuthenticated = false;
            AdminEmail = null;
            AdminName = null;
            OnAuthStateChanged?.Invoke();
        }
    }

    private async Task SignInCookieAsync(string email, string displayName)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null || httpContext.Response.HasStarted)
            return;

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, displayName),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Role, "Administrador")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });
    }
}