FROM node:24-alpine AS frontend
WORKDIR /src
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/Nucleo/Nucleo.csproj Nucleo/
COPY backend/Api/Api.csproj Api/
RUN dotnet restore Api/Api.csproj
COPY backend/ ./
RUN dotnet publish Api/Api.csproj -c Release --no-restore -o /out
COPY --from=frontend /src/dist/ /out/wwwroot/

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out/ ./
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown "$APP_UID" /home/app/.aspnet/DataProtection-Keys
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]
