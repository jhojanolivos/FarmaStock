@echo off
setlocal
cd /d "%~dp0"
if not exist "node_modules\express" (
  call npm.cmd ci --ignore-scripts --no-audit --no-fund
  if errorlevel 1 goto error
)
if not exist "..\.mysql\bin\mysqld.exe" (
  node scripts/descargar-mysql.js
  if errorlevel 1 goto error
)
node scripts/mysql-win.js %*
if errorlevel 1 goto error
exit /b 0
:error
echo Revisa el mensaje anterior y el README de FarmaStock.
pause
exit /b 1
