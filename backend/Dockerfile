FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY *.csproj .
RUN dotnet restore
COPY . .
# ADM-21 : version et commit affichés par Administration › Santé (fournis par la publication).
ARG VERSION=0.0.0-dev
ARG COMMIT=
RUN dotnet publish -c Release -o /app -p:Version=${VERSION} -p:SourceRevisionId=${COMMIT}

FROM mcr.microsoft.com/dotnet/aspnet:11.0
# Balayage réseau (CFG-46) : sans droits root, .NET passe par la commande ping. Sans elle, ou si le
# conteneur la refuse, la découverte se contente du sondage TCP.
RUN apt-get update \
 && apt-get install -y --no-install-recommends iputils-ping \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
# L'image aspnet:11.0 écoute déjà sur 8080 (HTTP_PORTS) : pas d'ASPNETCORE_URLS, qui ferait
# journaliser un avertissement de surcharge au démarrage. 8081 : port interne des fonctionnalités
# optionnelles (OPT-11), à ne jamais publier ; seules les routes /internal y répondent.
ENV ASPNETCORE_HTTP_PORTS=8080;8081
EXPOSE 8080 8081
# Aucun état à écrire hors de /tmp : l'utilisateur sans privilège de l'image suffit.
USER $APP_UID
ENTRYPOINT ["dotnet", "Tafarina.Api.dll"]
