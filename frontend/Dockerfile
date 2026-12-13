FROM docker.io/library/node:26-alpine AS build
WORKDIR /app
COPY package.json .
RUN npm install
COPY . .
# Source code URL shown in the interface (AGPLv3, section 13) — to be overridden by a fork
ARG VITE_SOURCE_URL
ENV VITE_SOURCE_URL=$VITE_SOURCE_URL
RUN npm run build

FROM docker.io/library/nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
