@echo off
REM Derler, gerekirse migration ekler ve testleri calistirir; ciktiyi kontrol.log dosyasina yazar.
chcp 65001 >nul
cd /d "%~dp0"
REM Model degistiyse eklenecek yeni migration'in adi (her yeni degisiklikte farkli bir ad verin).
set YENI_MIGRATION=MusteriSiparisleri
(
if exist vscode if not exist .vscode ren vscode .vscode
if exist github if not exist .github ren github .github
echo === dotnet ===
dotnet --list-sdks
dotnet tool restore
echo === derleme ===
dotnet build TelefoncuStok.slnx
if not exist src\TelefoncuStok.Data\Migrations (
  echo === migration: IlkSema ===
  dotnet ef migrations add IlkSema --project src\TelefoncuStok.Data
  dotnet build TelefoncuStok.slnx
)
dotnet ef migrations has-pending-model-changes --project src\TelefoncuStok.Data --no-build
if errorlevel 1 (
  echo === yeni migration: %YENI_MIGRATION% ===
  dotnet ef migrations add %YENI_MIGRATION% --project src\TelefoncuStok.Data
  dotnet build TelefoncuStok.slnx
)
echo === test ===
dotnet test tests\TelefoncuStok.Tests --no-build
echo === BITTI ===
) > kontrol.log 2>&1
