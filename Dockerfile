FROM node:24-alpine AS interfaz
WORKDIR /fuente
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilacion
WORKDIR /fuente
COPY backend/Nucleo/Nucleo.csproj Nucleo/
COPY backend/Api/Api.csproj Api/
RUN dotnet restore Api/Api.csproj
COPY backend/ ./
RUN dotnet publish Api/Api.csproj -c Release --no-restore -o /salida
COPY --from=interfaz /fuente/dist/ /salida/wwwroot/

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=compilacion /salida/ ./
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown "$APP_UID" /home/app/.aspnet/DataProtection-Keys
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]
