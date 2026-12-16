# 1) Compila l'API e il Client con l'SDK .NET 10 (tutti e due usano Shared, per i DTO)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/AcademyApp.Shared/ src/AcademyApp.Shared/
COPY src/AcademyApp.Api/ src/AcademyApp.Api/
COPY src/AcademyApp.Client/ src/AcademyApp.Client/
RUN dotnet publish src/AcademyApp.Api -c Release -o /app
RUN dotnet publish src/AcademyApp.Client -c Release -o /client

# 2) Esegue l'API con il solo runtime ASP.NET, in ascolto sulla porta 8080.
#    Il Client pubblicato va in wwwroot: l'API serve anche le pagine (vedi Program.cs).
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY --from=build /client/wwwroot ./wwwroot
ENTRYPOINT ["dotnet", "AcademyApp.Api.dll"]
