FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY Directory.Build.props .
COPY src/RemoteDotnetApi/RemoteDotnetApi.csproj src/RemoteDotnetApi/
RUN dotnet restore src/RemoteDotnetApi
COPY src/RemoteDotnetApi src/RemoteDotnetApi
RUN dotnet publish src/RemoteDotnetApi -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The offers are kept in /app/data, which must belong to the non-root user
RUN mkdir data && chown $APP_UID data
VOLUME /app/data
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "RemoteDotnetApi.dll"]
