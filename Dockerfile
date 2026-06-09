FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY . .
RUN dotnet publish ./src/TraceHub.Api/TraceHub.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN adduser --disabled-password --gecos "" tracehub && mkdir -p /app/data && chown -R tracehub:tracehub /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:5057
ENV TRACE_HUB_PORT=5057
EXPOSE 5057
VOLUME ["/app/data"]

USER tracehub
ENTRYPOINT ["dotnet", "TraceHub.Api.dll"]

