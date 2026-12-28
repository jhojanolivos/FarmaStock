<?php
namespace App\Nucleo;

/** Operación rechazada, por la web o por la API. El código es el estado HTTP. */
class ErrorNegocio extends \RuntimeException
{
    public function __construct(string $mensaje, int $codigoHttp = 422)
    {
        parent::__construct($mensaje, $codigoHttp);
    }
}
