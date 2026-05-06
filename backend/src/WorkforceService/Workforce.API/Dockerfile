FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/WorkforceService/Workforce.API/Workforce.API.csproj",                         "src/WorkforceService/Workforce.API/"]
COPY ["src/WorkforceService/Workforce.Application/Workforce.Application.csproj",         "src/WorkforceService/Workforce.Application/"]
COPY ["src/WorkforceService/Workforce.Domain/Workforce.Domain.csproj",                   "src/WorkforceService/Workforce.Domain/"]
COPY ["src/WorkforceService/Workforce.Infrastructure/Workforce.Infrastructure.csproj",   "src/WorkforceService/Workforce.Infrastructure/"]
COPY ["src/BuildingBlocks/HRMS.Shared/HRMS.Shared.csproj",                              "src/BuildingBlocks/HRMS.Shared/"]
COPY ["src/BuildingBlocks/HRMS.Messaging/HRMS.Messaging.csproj",                        "src/BuildingBlocks/HRMS.Messaging/"]
COPY ["src/BuildingBlocks/HRMS.Caching/HRMS.Caching.csproj",                            "src/BuildingBlocks/HRMS.Caching/"]

RUN dotnet restore "src/WorkforceService/Workforce.API/Workforce.API.csproj"

COPY . .

RUN dotnet publish "src/WorkforceService/Workforce.API/Workforce.API.csproj" -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Workforce.API.dll"]
