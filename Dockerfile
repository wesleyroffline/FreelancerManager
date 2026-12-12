# FreelancerManager — imagem de deploy (Render free via Docker).
# Build multi-stage: SDK compila/publica, runtime só executa.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaura primeiro só com os .csproj (camada cacheável).
COPY FreelancerManager.Domain/FreelancerManager.Domain.csproj FreelancerManager.Domain/
COPY FreelancerManager.Application/FreelancerManager.Application.csproj FreelancerManager.Application/
COPY FreelancerManager.Infrastructure/FreelancerManager.Infrastructure.csproj FreelancerManager.Infrastructure/
COPY FreelancerManager.API/FreelancerManager.API.csproj FreelancerManager.API/
RUN dotnet restore FreelancerManager.API/FreelancerManager.API.csproj

COPY FreelancerManager.Domain/ FreelancerManager.Domain/
COPY FreelancerManager.Application/ FreelancerManager.Application/
COPY FreelancerManager.Infrastructure/ FreelancerManager.Infrastructure/
COPY FreelancerManager.API/ FreelancerManager.API/
RUN dotnet publish FreelancerManager.API/FreelancerManager.API.csproj \
        -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .
# O Program.cs serve o front de ../FreelancerManagerWeb a partir do
# ContentRoot (/app), ou seja, /FreelancerManagerWeb no container.
COPY FreelancerManagerWeb/ /FreelancerManagerWeb/

# SQLite em /app/data, gravável pelo usuário não-root da imagem.
RUN mkdir -p /app/data \
    && chown -R $APP_UID:$APP_UID /app /FreelancerManagerWeb
USER $APP_UID

ENV ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__DefaultConnection="Data Source=/app/data/freelancer.db"

# A porta real vem da variável PORT da plataforma (lida no Program.cs);
# 8080 é só o padrão documentado da imagem.
EXPOSE 8080

ENTRYPOINT ["dotnet", "FreelancerManager.API.dll"]
