FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY Directory.Build.props Directory.Packages.props ./
COPY src/RemoteDotnetApi.Core/RemoteDotnetApi.Core.csproj src/RemoteDotnetApi.Core/
COPY src/RemoteDotnetApi.Infrastructure/RemoteDotnetApi.Infrastructure.csproj src/RemoteDotnetApi.Infrastructure/
COPY src/RemoteDotnetApi.Api/RemoteDotnetApi.Api.csproj src/RemoteDotnetApi.Api/
COPY src/RemoteDotnetApi.Collector/RemoteDotnetApi.Collector.csproj src/RemoteDotnetApi.Collector/
RUN dotnet restore src/RemoteDotnetApi.Api && dotnet restore src/RemoteDotnetApi.Collector
COPY src src
RUN dotnet publish src/RemoteDotnetApi.Api -c Release -o /api --no-restore \
    && dotnet publish src/RemoteDotnetApi.Collector -c Release -o /collector --no-restore

# docker build --target collector
FROM mcr.microsoft.com/dotnet/runtime:11.0 AS collector
WORKDIR /app
COPY --from=build /collector .
RUN mkdir data && chown $APP_UID data
VOLUME /app/data
USER $APP_UID
ENTRYPOINT ["dotnet", "RemoteDotnetApi.Collector.dll"]

# docker build --target api, also the default one
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS api
WORKDIR /app
COPY --from=build /api .
# The offers are kept in /app/data, which must belong to the non-root user
RUN mkdir data && chown $APP_UID data
VOLUME /app/data
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "RemoteDotnetApi.Api.dll"]
