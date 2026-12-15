@echo off
REM Derler ve testleri calistirir; ciktiyi kontrol.log dosyasina yazar.
REM Ilk calistirmada VS Code ayar klasorlerini yerlestirir ve ilk migrationi uretir.
chcp 65001 >nul
cd /d "%~dp0"
(
if exist vscode if not exist .vscode ren vscode .vscode
if exist github if not exist .github ren github .github
echo === dotnet ===
dotnet --list-sdks
dotnet tool restore
echo === derleme ===
dotnet build TelefoncuStok.slnx
if not exist src\TelefoncuStok.Data\Migrations (
  echo === migration ===
  dotnet ef migrations add IlkSema --project src\TelefoncuStok.Data
  dotnet build TelefoncuStok.slnx
)
echo === test ===
dotnet test tests\TelefoncuStok.Tests --no-build
echo === BITTI ===
) > kontrol.log 2>&1
