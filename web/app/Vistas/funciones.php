<?php
/** Ayudas para las vistas. */

use App\Servicios\InventarioServicio;

/** Escapa texto antes de mostrarlo (evita XSS). */
function e(mixed $valor): string
{
    return htmlspecialchars((string) $valor, ENT_QUOTES, 'UTF-8');
}

function fecha(string $valor): string
{
    return date('d/m/Y', strtotime($valor));
}

/** La API guarda la hora en UTC; aquí se muestra la de Colombia. */
function fechaHora(string $utc): string
{
    return (new DateTime($utc, new DateTimeZone('UTC')))
        ->setTimezone(new DateTimeZone('America/Bogota'))->format('d/m/Y H:i');
}

function csrf(): string
{
    return '<input type="hidden" name="csrf" value="' . e($_SESSION['csrf']) . '">';
}

/** Conserva el identificador si el formulario se vuelve a mostrar, para no registrar dos veces. */
function solicitud(array $datos): string
{
    return '<input type="hidden" name="solicitud_id" value="' . e($datos['solicitud_id'] ?? InventarioServicio::nuevaSolicitud()) . '">';
}

function mostrarError(?string $error): string
{
    return $error ? '<p class="aviso error" role="alert">' . e($error) . '</p>' : '';
}

/** Etiqueta de color según los días que faltan para vencer. */
function etiquetaVencimiento(string $vence): string
{
    $dias = (int) (new DateTime('today'))->diff(new DateTime($vence))->format('%r%a');
    if ($dias < 0) {
        return '<span class="etiqueta rojo">Vencido</span>';
    }
    if ($dias > 30) {
        return '';
    }
    $texto = $dias === 0 ? 'Vence hoy' : ($dias === 1 ? 'Vence mañana' : "Vence en $dias días");
    return "<span class=\"etiqueta ambar\">$texto</span>";
}

/** Opciones de una lista desplegable. */
function opciones(array $filas, callable $texto, mixed $elegido): string
{
    $html = '<option value="">Elige una opción</option>';
    foreach ($filas as $fila) {
        $marca = $fila['id'] == $elegido ? ' selected' : '';
        $html .= "<option value=\"{$fila['id']}\"$marca>" . e($texto($fila)) . '</option>';
    }
    return $html;
}
