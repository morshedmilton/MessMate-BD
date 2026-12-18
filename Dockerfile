# Stage 1: build and publish with the full .NET 10 SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so code-only changes reuse the cached NuGet layer.
COPY global.json MessMate.slnx ./
COPY MessMate/MessMate.csproj MessMate/
COPY MessMate.BLL/MessMate.BLL.csproj MessMate.BLL/
COPY MessMate.DAL/MessMate.DAL.csproj MessMate.DAL/
RUN dotnet restore MessMate/MessMate.csproj

COPY . .
RUN dotnet publish MessMate/MessMate.csproj -c Release -o /app --no-restore

# Stage 2: small runtime image, no SDK or source code.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
# Render sets PORT at runtime, so the listen URL is resolved when the container starts.
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet MessMate.dll"]
