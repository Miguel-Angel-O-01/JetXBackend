using JetX.Infrastructure.Models;
using Microsoft.Extensions.Configuration;
using Supabase;

namespace JetX.Infrastructure.Repositories;

public interface IOperationsRepository
{
    Task<List<ProfileModel>> ObtenerClientesAsync();
    Task<List<FlightRequestModel>> ObtenerVentasAsync();
    Task ActualizarEstadoVentaAsync(Guid id, string nuevoEstado);
}

public class SupabaseOperationsRepository : IOperationsRepository
{
    private readonly Client _client;

    public SupabaseOperationsRepository(IConfiguration configuration)
    {
        var url = configuration["SupabaseSettings:Url"]
            ?? throw new ArgumentNullException("SupabaseSettings:Url no configurado.");
        var key = configuration["SupabaseSettings:AnonKey"]
            ?? throw new ArgumentNullException("SupabaseSettings:AnonKey no configurado.");

        _client = new Client(url, key, new SupabaseOptions { AutoConnectRealtime = false });
    }

    public async Task<List<ProfileModel>> ObtenerClientesAsync()
    {
        await _client.InitializeAsync();
        var response = await _client.From<ProfileModel>()
            .Order(x => x.CreatedAt, Supabase.Postgrest.Constants.Ordering.Descending)
            .Get();

        return response.Models;
    }

    public async Task<List<FlightRequestModel>> ObtenerVentasAsync()
    {
        await _client.InitializeAsync();
        var response = await _client.From<FlightRequestModel>()
            .Order(x => x.CreatedAt, Supabase.Postgrest.Constants.Ordering.Descending)
            .Get();

        return response.Models;
    }

    public async Task ActualizarEstadoVentaAsync(Guid id, string nuevoEstado)
    {
        await _client.InitializeAsync();
        await _client.From<FlightRequestModel>()
            .Where(x => x.Id == id)
            .Set(x => x.Estado, nuevoEstado)
            .Update();
    }
}