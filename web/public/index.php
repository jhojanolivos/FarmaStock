<?php
/** Punto de entrada único: arma las capas y envía la petición al controlador. */

use App\Controladores\WebControlador;
use App\Nucleo\ClienteApi;
use App\Servicios\CatalogoServicio;
use App\Servicios\InventarioServicio;
use App\Servicios\SesionServicio;

$ruta = strtok($_SERVER['REQUEST_URI'], '?') ?: '/';
if (PHP_SAPI === 'cli-server' && $ruta !== '/' && is_file(__DIR__ . $ruta)) {
    return false; // archivos estáticos (CSS)
}

ini_set('display_errors', '0');
date_default_timezone_set('America/Bogota');

// App\Servicios\X  ->  app/Servicios/X.php
spl_autoload_register(function (string $clase) {
    $archivo = __DIR__ . '/../app/' . str_replace('\\', '/', substr($clase, 4)) . '.php';
    if (is_file($archivo)) {
        require $archivo;
    }
});

try {
    session_start(['cookie_httponly' => true, 'cookie_samesite' => 'Lax', 'use_strict_mode' => true]);
    // El token queda en el servidor PHP; el navegador nunca lo recibe.
    $api = new ClienteApi(require __DIR__ . '/../config/api.php', $_SESSION['token'] ?? null);

    (new WebControlador(new SesionServicio($api), new CatalogoServicio($api), new InventarioServicio($api)))
        ->atender($_SERVER['REQUEST_METHOD'], rtrim($ruta, '/') ?: '/');
} catch (Throwable $error) {
    error_log((string) $error); // el detalle queda en la consola, no en la página
    http_response_code(500);
    echo '<!doctype html><meta charset="utf-8"><title>Error</title><p>Ocurrió un error inesperado.</p>';
}
