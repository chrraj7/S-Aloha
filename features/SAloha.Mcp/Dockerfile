FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY *.csproj .
RUN dotnet restore
COPY . .
# ADM-21: version returned by the health check (supplied by the publication).
ARG VERSION=0.0.0-dev
ARG COMMIT=
RUN dotnet publish -c Release -o /app -p:Version=${VERSION} -p:SourceRevisionId=${COMMIT}

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
# Port 8080 (HTTP_PORTS of the aspnet image), on the compose network only: nginx relays
# /mcp to it, the API reads /health from it. No database, no secret, no state to write (MCP-02): the image's
# unprivileged user is enough.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "SAloha.Mcp.dll"]
