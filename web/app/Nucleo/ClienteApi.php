<?php
namespace App\Nucleo;

/** Única puerta hacia la API de FarmaStock: envía y recibe JSON con el token de la sesión. */
class ClienteApi
{
    public function __construct(private string $base, private ?string $token = null) {}

    public function get(string $ruta, array $filtros = []): array
    {
        return $this->enviar('GET', $ruta . ($filtros ? '?' . http_build_query($filtros) : ''));
    }

    public function enviar(string $metodo, string $ruta, ?array $datos = null): array
    {
        $encabezados = ['Accept: application/json', 'Connection: close'];
        if ($datos !== null) {
            $encabezados[] = 'Content-Type: application/json';
        }
        if ($this->token !== null) {
            $encabezados[] = "Authorization: Bearer {$this->token}";
        }
        $contexto = stream_context_create(['http' => [
            'method'          => $metodo,
            'header'          => $encabezados,
            'content'         => $datos === null ? '' : json_encode($datos, JSON_INVALID_UTF8_SUBSTITUTE),
            'timeout'         => 14,
            'follow_location' => 0,
            'ignore_errors'   => true, // para poder leer el mensaje de los errores 4xx
        ]]);

        $texto = @file_get_contents($this->base . $ruta, false, $contexto);
        if ($texto === false) {
            throw new ErrorNegocio('No hay conexión con el servidor de FarmaStock. Enciéndelo con iniciar-mysql.cmd e inténtalo de nuevo.', 503);
        }
        $estado = (int) (explode(' ', $http_response_header[0])[1] ?? 0);
        $respuesta = json_decode($texto, true);

        if ($estado < 200 || $estado > 299) {
            throw new ErrorNegocio($this->mensaje($respuesta), $estado >= 400 ? $estado : 502);
        }
        if ($estado !== 204 && !is_array($respuesta)) {
            throw new ErrorNegocio('El servidor no respondió en el formato esperado.', 502);
        }
        return $respuesta ?? [];
    }

    /** Une el error de la API con los campos que rechazó. */
    private function mensaje(mixed $respuesta): string
    {
        $mensaje = $respuesta['error'] ?? 'El servidor rechazó la solicitud';
        $campos = array_unique(array_column($respuesta['campos'] ?? [], 'campo'));
        if ($campos) {
            $mensaje .= '. Revisa: ' . str_replace('_', ' ', implode(', ', $campos));
        }
        return rtrim($mensaje, ".") . ".";
    }
}
