@echo off
REM Web surumunu baslatir ve tarayicida acar (http://localhost:5080). Durdurmak icin bu pencereyi kapatin.
cd /d "%~dp0"
dotnet run --project src\TelefoncuStok.Web --launch-profile http
