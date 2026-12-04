# NextGen Minds web image (Next.js standalone output).
# Build context: the frontend/ folder:
#   docker build -f frontend/Dockerfile --build-arg API_BASE_URL=http://ca-ngm-api-staging -t ngm-web frontend
#
# API_BASE_URL is baked in at build time (the /api rewrite is compiled into the build)
# and also set at run time for any server-side fetch.

FROM node:22-alpine AS deps
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci

FROM node:22-alpine AS build
WORKDIR /app
ENV NEXT_TELEMETRY_DISABLED=1
ARG API_BASE_URL
ENV API_BASE_URL=$API_BASE_URL
COPY --from=deps /app/node_modules ./node_modules
COPY . .
# Make sure a public folder exists so the runner COPY below never fails.
RUN mkdir -p public && npm run build

FROM node:22-alpine AS runner
WORKDIR /app
ENV NODE_ENV=production \
    NEXT_TELEMETRY_DISABLED=1 \
    PORT=3000 \
    HOSTNAME=0.0.0.0
ARG API_BASE_URL
ENV API_BASE_URL=$API_BASE_URL

COPY --from=build --chown=node:node /app/public ./public
COPY --from=build --chown=node:node /app/.next/standalone ./
COPY --from=build --chown=node:node /app/.next/static ./.next/static

USER node
EXPOSE 3000
CMD ["node", "server.js"]
