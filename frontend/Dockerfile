FROM node:22-alpine AS build
WORKDIR /app
ENV VITE_HRM_API_URL=/api/hrm/v1
COPY package*.json ./
RUN npm ci
COPY . .
RUN npm run build -- --mode lan

FROM nginx:1.27-alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
