FROM node:22-alpine AS build
WORKDIR /src
COPY frontend/ruru-frontend/package.json frontend/ruru-frontend/package-lock.json ./
RUN npm ci
COPY frontend/ruru-frontend/ .
RUN npm run build

FROM caddy:2-alpine
COPY deploy/Caddyfile /etc/caddy/Caddyfile
COPY --from=build /src/dist /srv
