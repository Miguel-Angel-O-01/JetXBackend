# 1. Etapa de compilación con SDK de .NET 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar los archivos de proyecto y restaurar dependencias
COPY ["JetX.BackOffice/JetX.BackOffice.csproj", "JetX.BackOffice/"]
COPY ["JetX.Application/JetX.Application.csproj", "JetX.Application/"]
COPY ["JetX.Domain/JetX.Domain.csproj", "JetX.Domain/"]
COPY ["JetX.Infrastructure/JetX.Infrastructure.csproj", "JetX.Infrastructure/"]
RUN dotnet restore "JetX.BackOffice/JetX.BackOffice.csproj"

# Copiar todo el código fuente y publicar en Release
COPY . .
WORKDIR "/src/JetX.BackOffice"
RUN dotnet publish "JetX.BackOffice.csproj" -c Release -o /app/publish /p:UseAppHost=false

# 2. Etapa de ejecución ligera con ASP.NET Core 10
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Exponer el puerto estándar que usa Render/Railway
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "JetX.BackOffice.dll"]