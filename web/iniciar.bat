@echo off
title FarmaStock - Sitio web
cd /d "%~dp0"
echo Sitio web: http://127.0.0.1:8000
echo Antes enciende el servidor de FarmaStock (backend\iniciar-mysql.cmd).
echo Para apagar el sitio, cierra esta ventana.
start "" http://127.0.0.1:8000
php -S 127.0.0.1:8000 -t public public/index.php
pause
