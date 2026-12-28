<?php
namespace App\Servicios;

use App\Nucleo\ClienteApi;

/** Lotes, entradas, salidas, bajas y alertas. El stock lo calcula siempre la API. */
class InventarioServicio
{
    public function __construct(private ClienteApi $api) {}

    public function resumen(): array
    {
        return $this->api->get('/dashboard');
    }

    public function alertas(): array
    {
        return $this->api->get('/alertas');
    }

    public function lotes(int $medicamentoId): array
    {
        return $this->api->get('/lotes', ['medicamento_id' => $medicamentoId]);
    }

    /** Hasta 100 movimientos, del más nuevo al más antiguo. */
    public function movimientos(?int $antesDe = null): array
    {
        return $this->api->get('/movimientos', $antesDe ? ['antes_de' => $antesDe] : []);
    }

    /** $tipo: entrada, salida o baja. Devuelve la respuesta de la API con el detalle por lote. */
    public function registrar(string $tipo, array $datos): array
    {
        $cuerpo = [
            'medicamento_id' => Entrada::entero($datos, 'medicamento_id', 'El medicamento'),
            'cantidad'       => Entrada::entero($datos, 'cantidad', 'La cantidad'),
            'solicitud_id'   => Entrada::texto($datos, 'solicitud_id'),
        ];
        if ($tipo === 'entrada') {
            $cuerpo += [
                'proveedor_id'      => Entrada::entero($datos, 'proveedor_id', 'El proveedor'),
                'numero_lote'       => Entrada::texto($datos, 'numero_lote'),
                'fecha_vencimiento' => Entrada::texto($datos, 'fecha_vencimiento'),
            ];
        } else {
            $motivo = Entrada::texto($datos, 'motivo');
            $cuerpo += $motivo !== '' ? ['motivo' => $motivo] : [];
            $cuerpo += $tipo === 'baja' ? ['lote_id' => Entrada::entero($datos, 'lote_id', 'El lote')] : [];
        }
        return $this->api->enviar('POST', "/{$tipo}s", $cuerpo);
    }

    /** Identifica cada formulario: si se envía dos veces, la API lo registra una sola vez. */
    public static function nuevaSolicitud(): string
    {
        $b = random_bytes(16);
        $b[6] = chr(ord($b[6]) & 0x0f | 0x40);
        $b[8] = chr(ord($b[8]) & 0x3f | 0x80);
        return vsprintf('%s%s-%s-%s-%s-%s%s%s', str_split(bin2hex($b), 4));
    }
}
