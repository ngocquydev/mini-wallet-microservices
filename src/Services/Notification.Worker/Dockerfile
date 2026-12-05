FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/BuildingBlocks/Shared.Contracts/Shared.Contracts.csproj src/BuildingBlocks/Shared.Contracts/
COPY src/BuildingBlocks/Shared.Observability/Shared.Observability.csproj src/BuildingBlocks/Shared.Observability/
COPY src/Services/Notification.Worker/Notification.Worker.csproj src/Services/Notification.Worker/
RUN dotnet restore "src/Services/Notification.Worker/Notification.Worker.csproj"
COPY src/ src/
RUN dotnet publish "src/Services/Notification.Worker/Notification.Worker.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false

# Shared.Observability references ASP.NET Core, including for the worker.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Notification.Worker.dll"]
