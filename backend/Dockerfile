# NextGen Minds API image.
# Build context: the REPO ROOT, because the root .editorconfig (analyzer settings that
# the build enforces) lives there:
#   docker build -f backend/Dockerfile -t ngm-api .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, so this layer is cached until a project file or package version changes.
COPY .editorconfig ./
COPY backend/Directory.Build.props backend/Directory.Packages.props backend/
COPY backend/src/NextGenMinds.Api/NextGenMinds.Api.csproj backend/src/NextGenMinds.Api/
RUN dotnet restore backend/src/NextGenMinds.Api/NextGenMinds.Api.csproj

COPY backend/src/ backend/src/
COPY backend/prompts/ backend/prompts/
COPY backend/schemas/ backend/schemas/
COPY backend/library-seed/ backend/library-seed/
RUN dotnet publish backend/src/NextGenMinds.Api/NextGenMinds.Api.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# Non-root user; the aspnet image listens on 8080 by default.
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "NextGenMinds.Api.dll"]
