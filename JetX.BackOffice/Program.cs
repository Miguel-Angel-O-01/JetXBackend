using JetX.Infrastructure.Services;
using JetX.Application.Interfaces;
using JetX.Infrastructure.Repositories;
using JetX.BackOffice.Components;
using Microsoft.AspNetCore.StaticFiles;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Inyección de dependencias para el BackOffice
builder.Services.AddScoped<IJetRepository, SupabaseJetRepository>();
builder.Services.AddScoped<IRouteRepository, SupabaseRouteRepository>();

// Configuración de tipos MIME para modelos 3D en wwwroot
var provider = new FileExtensionContentTypeProvider();
provider.Mappings[".glb"] = "model/gltf-binary";
provider.Mappings[".gltf"] = "model/gltf+json";

//Supabase services for flight operations and clients
builder.Services.AddScoped<IOperationsRepository, SupabaseOperationsRepository>();

// Dependency injection for the BackOffice authentication service
builder.Services.AddScoped<JetX.BackOffice.Services.BackOfficeAuthService>();

//app.UseStaticFiles(new StaticFileOptions
//{
//    ContentTypeProvider = provider
//});
builder.Services.AddHttpClient<OpenSkyTrafficService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
