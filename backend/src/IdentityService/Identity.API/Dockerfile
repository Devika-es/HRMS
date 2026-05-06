FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/IdentityService/Identity.API/Identity.API.csproj",                         "src/IdentityService/Identity.API/"]
COPY ["src/IdentityService/Identity.Application/Identity.Application.csproj",         "src/IdentityService/Identity.Application/"]
COPY ["src/IdentityService/Identity.Domain/Identity.Domain.csproj",                   "src/IdentityService/Identity.Domain/"]
COPY ["src/IdentityService/Identity.Infrastructure/Identity.Infrastructure.csproj",   "src/IdentityService/Identity.Infrastructure/"]
COPY ["src/BuildingBlocks/HRMS.Shared/HRMS.Shared.csproj",                            "src/BuildingBlocks/HRMS.Shared/"]
COPY ["src/BuildingBlocks/HRMS.Messaging/HRMS.Messaging.csproj",                      "src/BuildingBlocks/HRMS.Messaging/"]
COPY ["src/BuildingBlocks/HRMS.Caching/HRMS.Caching.csproj",                          "src/BuildingBlocks/HRMS.Caching/"]

RUN dotnet restore "src/IdentityService/Identity.API/Identity.API.csproj"

COPY . .

RUN dotnet publish "src/IdentityService/Identity.API/Identity.API.csproj" -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Identity.API.dll"]
