# 1) Compila l'API con l'SDK .NET 10 (serve anche Shared, per i DTO)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/AcademyApp.Shared/ src/AcademyApp.Shared/
COPY src/AcademyApp.Api/ src/AcademyApp.Api/
RUN dotnet publish src/AcademyApp.Api -c Release -o /app

# 2) Esegue l'API con il solo runtime ASP.NET, in ascolto sulla porta 8080
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "AcademyApp.Api.dll"]
