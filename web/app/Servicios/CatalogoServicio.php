<?php
namespace App\Servicios;

use App\Nucleo\ClienteApi;
use App\Nucleo\ErrorNegocio;

/** Medicamentos, categorías y proveedores. */
class CatalogoServicio
{
    public function __construct(private ClienteApi $api) {}

    /** Une los datos de cada medicamento con sus existencias. Busca por nombre, código, principio activo o categoría. */
    public function medicamentos(string $buscar = ''): array
    {
        $categorias = array_column($this->categorias(), 'nombre', 'id');
        $existencias = array_column($this->api->get('/inventario'), null, 'id');
        $lista = [];
        foreach ($this->api->get('/medicamentos') as $m) {
            $m['categoria'] = $categorias[$m['categoria_id']] ?? '';
            $m += $existencias[$m['id']] ?? ['disponible' => 0, 'vencido' => 0];
            $texto = "{$m['nombre']} {$m['codigo_barras']} {$m['principio_activo']} {$m['categoria']}";
            if ($buscar === '' || mb_stripos($texto, $buscar) !== false) {
                $lista[] = $m;
            }
        }
        return $lista;
    }

    public function medicamento(int $id): array
    {
        foreach ($this->medicamentos() as $m) {
            if ($m['id'] === $id) {
                return $m;
            }
        }
        throw new ErrorNegocio('El medicamento no existe.', 404);
    }

    /** Crea (sin id) o edita (con id). */
    public function guardarMedicamento(array $datos, ?int $id = null): void
    {
        $medicamento = [
            'codigo_barras'    => Entrada::texto($datos, 'codigo_barras'),
            'nombre'           => Entrada::texto($datos, 'nombre'),
            'principio_activo' => Entrada::texto($datos, 'principio_activo'),
            'concentracion'    => Entrada::texto($datos, 'concentracion'),
            'presentacion'     => Entrada::texto($datos, 'presentacion'),
            'categoria_id'     => Entrada::entero($datos, 'categoria_id', 'La categoría'),
            'stock_minimo'     => Entrada::entero($datos, 'stock_minimo', 'El stock mínimo', 0),
        ];
        $id ? $this->api->enviar('PUT', "/medicamentos/$id", $medicamento)
            : $this->api->enviar('POST', '/medicamentos', $medicamento);
    }

    public function cambiarEstado(int $id, bool $activo): void
    {
        $this->api->enviar('PATCH', "/medicamentos/$id/estado", ['activo' => $activo]);
    }

    public function categorias(): array
    {
        return $this->api->get('/categorias');
    }

    public function crearCategoria(array $datos): void
    {
        $this->api->enviar('POST', '/categorias', ['nombre' => Entrada::texto($datos, 'nombre')]);
    }

    public function proveedores(): array
    {
        return $this->api->get('/proveedores');
    }

    public function crearProveedor(array $datos): void
    {
        $this->api->enviar('POST', '/proveedores', [
            'nombre'   => Entrada::texto($datos, 'nombre'),
            'nit'      => Entrada::texto($datos, 'nit'),
            'telefono' => Entrada::texto($datos, 'telefono') ?: null,
        ]);
    }
}
