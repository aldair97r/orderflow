FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/Shared/BuildingBlocks/OrderFlow.BuildingBlocks.csproj src/Shared/BuildingBlocks/
COPY src/Shared/BuildingBlocks.Application/OrderFlow.BuildingBlocks.Application.csproj src/Shared/BuildingBlocks.Application/
COPY src/Shared/BuildingBlocks.Infrastructure/OrderFlow.BuildingBlocks.Infrastructure.csproj src/Shared/BuildingBlocks.Infrastructure/
COPY src/Modules/Ordering/Contracts/OrderFlow.Ordering.Contracts.csproj src/Modules/Ordering/Contracts/
COPY src/Modules/Ordering/Domain/OrderFlow.Ordering.Domain.csproj src/Modules/Ordering/Domain/
COPY src/Modules/Ordering/Application/OrderFlow.Ordering.Application.csproj src/Modules/Ordering/Application/
COPY src/Modules/Ordering/Infrastructure/OrderFlow.Ordering.Infrastructure.csproj src/Modules/Ordering/Infrastructure/
COPY src/Modules/Inventory/Contracts/OrderFlow.Inventory.Contracts.csproj src/Modules/Inventory/Contracts/
COPY src/Modules/Inventory/Domain/OrderFlow.Inventory.Domain.csproj src/Modules/Inventory/Domain/
COPY src/Modules/Inventory/Application/OrderFlow.Inventory.Application.csproj src/Modules/Inventory/Application/
COPY src/Modules/Inventory/Infrastructure/OrderFlow.Inventory.Infrastructure.csproj src/Modules/Inventory/Infrastructure/
COPY src/Worker/OrderFlow.Worker.csproj src/Worker/
RUN dotnet restore src/Worker/OrderFlow.Worker.csproj
COPY src/ src/
RUN dotnet publish src/Worker/OrderFlow.Worker.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "OrderFlow.Worker.dll"]