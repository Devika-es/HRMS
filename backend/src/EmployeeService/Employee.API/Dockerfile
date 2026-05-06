FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/EmployeeService/Employee.API/Employee.API.csproj",                         "src/EmployeeService/Employee.API/"]
COPY ["src/EmployeeService/Employee.Application/Employee.Application.csproj",         "src/EmployeeService/Employee.Application/"]
COPY ["src/EmployeeService/Employee.Domain/Employee.Domain.csproj",                   "src/EmployeeService/Employee.Domain/"]
COPY ["src/EmployeeService/Employee.Infrastructure/Employee.Infrastructure.csproj",   "src/EmployeeService/Employee.Infrastructure/"]
COPY ["src/BuildingBlocks/HRMS.Shared/HRMS.Shared.csproj",                            "src/BuildingBlocks/HRMS.Shared/"]
COPY ["src/BuildingBlocks/HRMS.Messaging/HRMS.Messaging.csproj",                      "src/BuildingBlocks/HRMS.Messaging/"]
COPY ["src/BuildingBlocks/HRMS.Caching/HRMS.Caching.csproj",                          "src/BuildingBlocks/HRMS.Caching/"]

RUN dotnet restore "src/EmployeeService/Employee.API/Employee.API.csproj"

COPY . .

RUN dotnet publish "src/EmployeeService/Employee.API/Employee.API.csproj" -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Employee.API.dll"]
