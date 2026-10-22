FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached until a project file changes.
COPY global.json nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/Ofertownia.Candidates.Api/Ofertownia.Candidates.Api.csproj src/Ofertownia.Candidates.Api/
COPY src/Ofertownia.Candidates/Ofertownia.Candidates.csproj src/Ofertownia.Candidates/
COPY src/Ofertownia.Candidates.Database/Ofertownia.Candidates.Database.csproj src/Ofertownia.Candidates.Database/
COPY src/Ofertownia.Candidates.Contracts/Ofertownia.Candidates.Contracts.csproj src/Ofertownia.Candidates.Contracts/
RUN dotnet restore src/Ofertownia.Candidates.Api/Ofertownia.Candidates.Api.csproj

COPY src/ src/
RUN dotnet publish src/Ofertownia.Candidates.Api/Ofertownia.Candidates.Api.csproj \
    --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true
WORKDIR /app

COPY --from=build /app/publish ./
COPY seed/ ./seed/

USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ofertownia.Candidates.Api.dll"]
