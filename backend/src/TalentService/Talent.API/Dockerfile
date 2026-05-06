FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/TalentService/Talent.API/Talent.API.csproj",                         "src/TalentService/Talent.API/"]
COPY ["src/TalentService/Talent.Application/Talent.Application.csproj",         "src/TalentService/Talent.Application/"]
COPY ["src/TalentService/Talent.Domain/Talent.Domain.csproj",                   "src/TalentService/Talent.Domain/"]
COPY ["src/TalentService/Talent.Infrastructure/Talent.Infrastructure.csproj",   "src/TalentService/Talent.Infrastructure/"]
COPY ["src/BuildingBlocks/HRMS.Shared/HRMS.Shared.csproj",                      "src/BuildingBlocks/HRMS.Shared/"]
COPY ["src/BuildingBlocks/HRMS.Messaging/HRMS.Messaging.csproj",                "src/BuildingBlocks/HRMS.Messaging/"]
COPY ["src/BuildingBlocks/HRMS.Caching/HRMS.Caching.csproj",                    "src/BuildingBlocks/HRMS.Caching/"]

RUN dotnet restore "src/TalentService/Talent.API/Talent.API.csproj"

COPY . .

RUN dotnet publish "src/TalentService/Talent.API/Talent.API.csproj" -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Talent.API.dll"]
