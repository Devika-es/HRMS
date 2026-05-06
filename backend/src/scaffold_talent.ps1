New-Item -ItemType Directory -Force -Path "c:\HRMS_SPRINT\HRMS\backend\src\TalentService"
Set-Location "c:\HRMS_SPRINT\HRMS\backend\src\TalentService"

dotnet new webapi -n Talent.API -f net10.0
dotnet new classlib -n Talent.Application -f net10.0
dotnet new classlib -n Talent.Domain -f net10.0
dotnet new classlib -n Talent.Infrastructure -f net10.0

dotnet sln c:\HRMS_SPRINT\HRMS\HRMS.Microservices.slnx add Talent.API\Talent.API.csproj --solution-folder "backend\src\TalentService"
dotnet sln c:\HRMS_SPRINT\HRMS\HRMS.Microservices.slnx add Talent.Application\Talent.Application.csproj --solution-folder "backend\src\TalentService"
dotnet sln c:\HRMS_SPRINT\HRMS\HRMS.Microservices.slnx add Talent.Domain\Talent.Domain.csproj --solution-folder "backend\src\TalentService"
dotnet sln c:\HRMS_SPRINT\HRMS\HRMS.Microservices.slnx add Talent.Infrastructure\Talent.Infrastructure.csproj --solution-folder "backend\src\TalentService"
