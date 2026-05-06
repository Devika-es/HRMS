FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/PayrollService/Payroll.API/Payroll.API.csproj",                         "src/PayrollService/Payroll.API/"]
COPY ["src/PayrollService/Payroll.Application/Payroll.Application.csproj",         "src/PayrollService/Payroll.Application/"]
COPY ["src/PayrollService/Payroll.Domain/Payroll.Domain.csproj",                   "src/PayrollService/Payroll.Domain/"]
COPY ["src/PayrollService/Payroll.Infrastructure/Payroll.Infrastructure.csproj",   "src/PayrollService/Payroll.Infrastructure/"]
COPY ["src/BuildingBlocks/HRMS.Shared/HRMS.Shared.csproj",                        "src/BuildingBlocks/HRMS.Shared/"]
COPY ["src/BuildingBlocks/HRMS.Messaging/HRMS.Messaging.csproj",                  "src/BuildingBlocks/HRMS.Messaging/"]
COPY ["src/BuildingBlocks/HRMS.Caching/HRMS.Caching.csproj",                      "src/BuildingBlocks/HRMS.Caching/"]

RUN dotnet restore "src/PayrollService/Payroll.API/Payroll.API.csproj"

COPY . .

RUN dotnet publish "src/PayrollService/Payroll.API/Payroll.API.csproj" -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Payroll.API.dll"]
