FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /src
COPY global.json ./
COPY backend/ backend/
RUN dotnet publish backend/src/BestSecret.Api/BestSecret.Api.csproj -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS runtime
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /data/images \
    && chown "$APP_UID" /data/images
COPY --from=build /publish/ ./
ENV ASPNETCORE_ENVIRONMENT=Production \
    Kestrel__Endpoints__Http__Url=http://0.0.0.0:8080 \
    Storage__ImagesPath=/data/images
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "BestSecret.Api.dll"]
