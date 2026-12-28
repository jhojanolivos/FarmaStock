<?php
namespace App\Servicios;

use App\Nucleo\ClienteApi;

class SesionServicio
{
    public function __construct(private ClienteApi $api) {}

    /** Devuelve ['token' => ..., 'usuario' => ...] o lanza un error 401. */
    public function entrar(array $datos): array
    {
        return $this->api->enviar('POST', '/auth/login', [
            'correo'   => Entrada::texto($datos, 'correo'),
            'password' => is_string($datos['clave'] ?? null) ? $datos['clave'] : '',
        ]);
    }

    /** Administrador (1) y farmacéutico (2) editan catálogos y dan de baja; el auxiliar (3) no. */
    public static function esGestor(array $usuario): bool
    {
        return $usuario['rol_id'] <= 2;
    }
}
