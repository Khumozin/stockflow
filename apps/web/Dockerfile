# Build from apps/web: docker build -f apps/web/Dockerfile apps/web
FROM --platform=$BUILDPLATFORM node:22-alpine AS build
WORKDIR /app
# The lock file is written by the npm version in package.json's packageManager; older npm cannot read it.
RUN npm install -g npm@11.16.0
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npx ng build --configuration production

FROM nginxinc/nginx-unprivileged:alpine AS runtime
# Pull in security fixes for OS packages the base image has not rolled out yet (Trivy gate in CI).
USER root
RUN apk upgrade --no-cache
USER 101
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/web/browser /usr/share/nginx/html
EXPOSE 8080
