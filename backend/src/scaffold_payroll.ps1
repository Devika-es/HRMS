New-Item -ItemType Directory -Force -Path "c:\HRMS_SPRINT\HRMS\backend\src\PayrollService"
Set-Location "c:\HRMS_SPRINT\HRMS\backend\src\PayrollService"

dotnet new webapi -n Payroll.API -f net10.0
dotnet new classlib -n Payroll.Application -f net10.0
dotnet new classlib -n Payroll.Domain -f net10.0
dotnet new classlib -n Payroll.Infrastructure -f net10.0

dotnet sln c:\HRMS_SPRINT\HRMS\HRMS.Microservices.slnx add Payroll.API\Payroll.API.csproj --solution-folder "backend\src\PayrollService"
dotnet sln c:\HRMS_SPRINT\HRMS\HRMS.Microservices.slnx add Payroll.Application\Payroll.Application.csproj --solution-folder "backend\src\PayrollService"
dotnet sln c:\HRMS_SPRINT\HRMS\HRMS.Microservices.slnx add Payroll.Domain\Payroll.Domain.csproj --solution-folder "backend\src\PayrollService"
dotnet sln c:\HRMS_SPRINT\HRMS\HRMS.Microservices.slnx add Payroll.Infrastructure\Payroll.Infrastructure.csproj --solution-folder "backend\src\PayrollService"
