# Multi-stage image: the SDK stage restores, compiles, and publishes; the runtime stage carries only the published app.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first so NuGet restore is cached until a project file changes.
COPY src/SimpleTicketDesk.Domain/SimpleTicketDesk.Domain.csproj src/SimpleTicketDesk.Domain/
COPY src/SimpleTicketDesk.Application/SimpleTicketDesk.Application.csproj src/SimpleTicketDesk.Application/
COPY src/SimpleTicketDesk.Infrastructure/SimpleTicketDesk.Infrastructure.csproj src/SimpleTicketDesk.Infrastructure/
COPY src/SimpleTicketDesk.Web/SimpleTicketDesk.Web.csproj src/SimpleTicketDesk.Web/
RUN dotnet restore src/SimpleTicketDesk.Web/SimpleTicketDesk.Web.csproj

COPY src/ src/
RUN dotnet publish src/SimpleTicketDesk.Web/SimpleTicketDesk.Web.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Runtime image: configuration comes from environment variables supplied by docker-compose or the host platform.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Container listens on plain HTTP inside the Docker network; TLS is expected to terminate at a reverse proxy in production.
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
RUN mkdir -p /app/App_Data/attachments && chown -R $APP_UID:$APP_UID /app/App_Data
USER $APP_UID

ENTRYPOINT ["dotnet", "SimpleTicketDesk.Web.dll"]
