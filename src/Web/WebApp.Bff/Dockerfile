# Build from the repository root: make docker-build
FROM node:22-slim AS spa
WORKDIR /spa
COPY src/Web/WebApp.Spa/package.json src/Web/WebApp.Spa/package-lock.json ./
RUN npm ci
COPY src/Web/WebApp.Spa/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS bff
WORKDIR /src
COPY .editorconfig Directory.Build.props Directory.Packages.props nuget.config ./
COPY tools/Dilcore.Analyzers/ tools/Dilcore.Analyzers/
COPY src/Common/ src/Common/
COPY src/WebApi.Client/ src/WebApi.Client/
COPY src/Identity/Identity.Contracts/ src/Identity/Identity.Contracts/
COPY src/Tenancy/Tenancy.Contracts/ src/Tenancy/Tenancy.Contracts/
COPY src/Blueprints/Blueprints.Contracts/ src/Blueprints/Blueprints.Contracts/
COPY src/Data/Data.Contracts/ src/Data/Data.Contracts/
COPY src/Web/WebApp.Bff/ src/Web/WebApp.Bff/
RUN dotnet publish src/Web/WebApp.Bff/WebApp.Bff.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
ARG BUILD_VERSION=1.0.0
ENV BUILD_VERSION=$BUILD_VERSION
WORKDIR /app
COPY --from=bff /app/publish ./
COPY --from=spa /spa/dist ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "WebApp.Bff.dll"]