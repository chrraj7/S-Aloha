FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY *.csproj .
RUN dotnet restore
COPY . .
# ADM-21: version and commit shown by Administration › Health (supplied by the publication).
ARG VERSION=0.0.0-dev
ARG COMMIT=
RUN dotnet publish -c Release -o /app -p:Version=${VERSION} -p:SourceRevisionId=${COMMIT}

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
# The aspnet:11.0 image already listens on 8080 (HTTP_PORTS): no ASPNETCORE_URLS, which would
# log an override warning at start-up. 8081: internal port of the optional features
# (OPT-11), never to be published; only the /internal routes answer there.
ENV ASPNETCORE_HTTP_PORTS=8080;8081
EXPOSE 8080 8081
ENTRYPOINT ["dotnet", "SAloha.Api.dll"]
