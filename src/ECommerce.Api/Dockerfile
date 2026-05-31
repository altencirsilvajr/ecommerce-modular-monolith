FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ECommerce.sln ./
COPY src/ECommerce.Api/ECommerce.Api.csproj src/ECommerce.Api/
COPY src/ECommerce.Shared/ECommerce.Shared.csproj src/ECommerce.Shared/
COPY src/ECommerce.Modules.Catalog/ECommerce.Modules.Catalog.csproj src/ECommerce.Modules.Catalog/
COPY src/ECommerce.Modules.Inventory/ECommerce.Modules.Inventory.csproj src/ECommerce.Modules.Inventory/
COPY src/ECommerce.Modules.Orders/ECommerce.Modules.Orders.csproj src/ECommerce.Modules.Orders/
COPY src/ECommerce.Modules.Payments/ECommerce.Modules.Payments.csproj src/ECommerce.Modules.Payments/
COPY src/ECommerce.Modules.Users/ECommerce.Modules.Users.csproj src/ECommerce.Modules.Users/
RUN dotnet restore src/ECommerce.Api/ECommerce.Api.csproj
COPY . .
RUN dotnet publish src/ECommerce.Api/ECommerce.Api.csproj --configuration Release --no-restore --output /app/publish

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ECommerce.Api.dll"]
