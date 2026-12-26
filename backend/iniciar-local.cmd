@echo off
setlocal
cd /d "%~dp0"
node -e "require('node:sqlite')" >nul 2>&1
if errorlevel 1 (
  echo Para SQLite, instala o activa Node.js 24 con npm.
  echo Para usar MySQL, ejecuta iniciar-mysql.cmd.
  pause
  exit /b 1
)
if not exist "node_modules\express" (
  call npm.cmd ci --ignore-scripts --no-audit --no-fund
  if errorlevel 1 goto error
)
node scripts/setup.js --sqlite
if errorlevel 1 goto error
echo Acceso inicial en backend\acceso-sqlite.local
node src/server.js --sqlite
if errorlevel 1 goto error
exit /b 0
:error
echo No se pudo iniciar FarmaStock. Revisa el error anterior.
pause
exit /b 1
