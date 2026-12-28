<?php
namespace App\Servicios;

use App\Nucleo\ErrorNegocio;

/** Convierte los textos del formulario a los tipos que exige la API. */
class Entrada
{
    public static function texto(array $datos, string $campo): string
    {
        return is_string($datos[$campo] ?? null) ? trim($datos[$campo]) : '';
    }

    public static function entero(array $datos, string $campo, string $etiqueta, int $minimo = 1): int
    {
        $valor = filter_var($datos[$campo] ?? null, FILTER_VALIDATE_INT);
        if ($valor === false || $valor < $minimo) {
            throw new ErrorNegocio("$etiqueta debe ser un número entero desde $minimo.");
        }
        return $valor;
    }
}
