# syntax=docker/dockerfile:1.7
# One image: the .NET API serves the built React app. Postgres runs as its own container.

# ---------- client: build the React app
FROM node:24-alpine AS client
WORKDIR /client
COPY src/client/package.json src/client/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/client/ ./
RUN npm run build

# ---------- server: restore (cached by csproj), then publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS server
WORKDIR /src
COPY global.json NorthPole.sln ./
COPY src/server/NorthPole.Core/NorthPole.Core.csproj src/server/NorthPole.Core/
COPY src/server/NorthPole.Data/NorthPole.Data.csproj src/server/NorthPole.Data/
COPY src/server/NorthPole.Api/NorthPole.Api.csproj src/server/NorthPole.Api/
RUN dotnet restore src/server/NorthPole.Api/NorthPole.Api.csproj
COPY src/server/ src/server/
RUN dotnet publish src/server/NorthPole.Api/NorthPole.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# ---------- runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DataProtection__KeysPath=/app/keys \
    DOTNET_gcServer=0
COPY --from=server /app ./
COPY --from=client /client/dist ./wwwroot
# Keys volume must be writable by the non-root "app" user that ships with the image.
RUN mkdir -p /app/keys && chown -R app:app /app/keys
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "NorthPole.Api.dll"]
