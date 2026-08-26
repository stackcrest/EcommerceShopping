# Multi-stage Dockerfile for LuxeWear.Web (ASP.NET Core 8 MVC)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY LuxeWear.sln ./
COPY Directory.Build.props ./
COPY src/LuxeWear.Domain/LuxeWear.Domain.csproj src/LuxeWear.Domain/
COPY src/LuxeWear.Application/LuxeWear.Application.csproj src/LuxeWear.Application/
COPY src/LuxeWear.Infrastructure/LuxeWear.Infrastructure.csproj src/LuxeWear.Infrastructure/
COPY src/LuxeWear.Web/LuxeWear.Web.csproj src/LuxeWear.Web/

RUN dotnet restore src/LuxeWear.Web/LuxeWear.Web.csproj

COPY src/ ./src/
RUN dotnet publish src/LuxeWear.Web/LuxeWear.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "LuxeWear.Web.dll"]
