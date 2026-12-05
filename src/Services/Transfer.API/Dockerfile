FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/BuildingBlocks/Shared.Contracts/Shared.Contracts.csproj src/BuildingBlocks/Shared.Contracts/
COPY src/BuildingBlocks/Shared.Observability/Shared.Observability.csproj src/BuildingBlocks/Shared.Observability/
COPY src/Services/Transfer.API/Transfer.API.csproj src/Services/Transfer.API/
RUN dotnet restore "src/Services/Transfer.API/Transfer.API.csproj"
COPY src/ src/
RUN dotnet publish "src/Services/Transfer.API/Transfer.API.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false

# Shared.Observability references ASP.NET Core, including for the worker.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Transfer.API.dll"]
