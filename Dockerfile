# ── Estágio de build ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

RUN apt-get update && apt-get install -y --no-install-recommends \
    unixodbc unixodbc-dev freetds-dev freetds-bin tdsodbc \
    && rm -rf /var/lib/apt/lists/* \
    && echo "[FreeTDS]\nDescription=FreeTDS Driver\nDriver=/usr/lib/x86_64-linux-gnu/odbc/libtdsodbc.so\nSetup=/usr/lib/x86_64-linux-gnu/odbc/libtdsS.so" > /etc/odbcinst.ini

COPY Secretaria.Api.csproj .
RUN dotnet restore

COPY . .
RUN dotnet publish Secretaria.Api.csproj -c Release -o /app/publish --no-restore

# ── Estágio de runtime ────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends \
    unixodbc freetds-bin tdsodbc \
    && rm -rf /var/lib/apt/lists/* \
    && echo "[FreeTDS]\nDescription=FreeTDS Driver\nDriver=/usr/lib/x86_64-linux-gnu/odbc/libtdsodbc.so\nSetup=/usr/lib/x86_64-linux-gnu/odbc/libtdsS.so" > /etc/odbcinst.ini

COPY --from=build /app/publish .

# Diretório de dados persistente (mapeado como volume no docker-compose)
RUN mkdir -p /app/data

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "Secretaria.Api.dll"]
