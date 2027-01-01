FROM docker.io/library/node:26-alpine AS build
WORKDIR /app
# Les versions du fichier de verrouillage, celles que la CI contrôle (npm ci, npm audit).
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
# URL du code source affichée dans l'interface (AGPLv3, section 13) — à surcharger par un fork
ARG VITE_SOURCE_URL
ENV VITE_SOURCE_URL=$VITE_SOURCE_URL
RUN npm run build

FROM docker.io/library/nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
# Sans privilège (docker-compose.yml, service web) : /tmp est le seul répertoire inscriptible.
RUN sed -i 's|^pid .*|pid /tmp/nginx.pid;|' /etc/nginx/nginx.conf
EXPOSE 80
