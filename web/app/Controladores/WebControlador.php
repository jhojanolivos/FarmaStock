<?php
namespace App\Controladores;

use App\Nucleo\ErrorNegocio;
use App\Servicios\CatalogoServicio;
use App\Servicios\InventarioServicio;
use App\Servicios\SesionServicio;

/** Recibe cada petición del navegador, llama a los servicios y muestra una vista. */
class WebControlador
{
    public function __construct(
        private SesionServicio $sesion,
        private CatalogoServicio $catalogo,
        private InventarioServicio $inventario,
    ) {}

    public function atender(string $metodo, string $ruta): void
    {
        $_SESSION['csrf'] ??= bin2hex(random_bytes(32));

        // Protección CSRF: todo formulario debe traer el código de la sesión.
        if ($metodo === 'POST' && !hash_equals($_SESSION['csrf'], $this->campo('csrf'))) {
            $this->avisar('El formulario venció. Inténtalo de nuevo.', 'error');
            $this->ir('/');
            return;
        }
        if ($ruta === '/login') {
            $this->login($metodo);
            return;
        }
        if (!isset($_SESSION['usuario'])) {
            $this->ir('/login');
            return;
        }

        try {
            $this->resolver($metodo, $ruta);
        } catch (ErrorNegocio $error) {
            if ($error->getCode() === 401) { // el token dura 2 horas
                $this->cerrar('Tu sesión venció. Entra de nuevo.');
                return;
            }
            http_response_code($error->getCode());
            $this->vista('error', ['titulo' => 'No se pudo completar', 'mensaje' => $error->getMessage()]);
        }
    }

    private function resolver(string $metodo, string $ruta): void
    {
        if (preg_match('#^/medicamentos/(\d{1,9})/(editar|estado|lotes)$#D', $ruta, $m)) {
            $id = (int) $m[1];
            if ($m[2] === 'editar') {
                $this->formularioMedicamento($metodo, $id);
                return;
            }
            if ($m[2] === 'lotes') {
                $this->lotes($metodo, $id);
                return;
            }
            if ($metodo === 'POST') {
                $activo = $this->campo('activo') === '1';
                $this->catalogo->cambiarEstado($id, $activo);
                $this->avisar($activo ? 'Medicamento activado.' : 'Medicamento desactivado.');
                $this->ir('/medicamentos');
                return;
            }
        }
        match ("$metodo $ruta") {
            'GET /'                                               => $this->panel(),
            'GET /medicamentos'                                   => $this->medicamentos(),
            'GET /medicamentos/nuevo', 'POST /medicamentos/nuevo' => $this->formularioMedicamento($metodo),
            'GET /entradas', 'POST /entradas'                     => $this->movimiento($metodo, 'entrada'),
            'GET /salidas', 'POST /salidas'                       => $this->movimiento($metodo, 'salida'),
            'GET /movimientos'                                    => $this->historial(),
            'GET /catalogos', 'POST /catalogos'                   => $this->catalogos($metodo),
            'POST /logout'                                        => $this->cerrar('Sesión cerrada.'),
            default => throw new ErrorNegocio('La página no existe.', 404),
        };
    }

    private function login(string $metodo): void
    {
        $error = null;
        if ($metodo === 'POST') {
            try {
                $respuesta = $this->sesion->entrar($_POST);
                session_regenerate_id(true);
                $_SESSION['token'] = $respuesta['token'];
                $_SESSION['usuario'] = $respuesta['usuario'];
                $this->ir('/');
                return;
            } catch (ErrorNegocio $e) {
                http_response_code($e->getCode());
                $error = $e->getMessage();
            }
        }
        $this->vista('login', ['titulo' => 'Iniciar sesión', 'error' => $error, 'correo' => $this->campo('correo')]);
    }

    private function cerrar(string $aviso): void
    {
        $_SESSION = [];
        session_regenerate_id(true);
        $this->avisar($aviso);
        $this->ir('/login');
    }

    private function panel(): void
    {
        $this->vista('panel', [
            'titulo' => 'Inicio', 'resumen' => $this->inventario->resumen(), 'alertas' => $this->inventario->alertas(),
        ]);
    }

    private function medicamentos(): void
    {
        $buscar = trim($this->campo('buscar', $_GET));
        $this->vista('medicamentos', [
            'titulo' => 'Medicamentos', 'buscar' => $buscar,
            'medicamentos' => $this->catalogo->medicamentos($buscar),
        ]);
    }

    /** Sirve para crear (sin id) y para editar (con id). */
    private function formularioMedicamento(string $metodo, ?int $id = null): void
    {
        $datos = $id ? $this->catalogo->medicamento($id) : [];
        $error = null;
        if ($metodo === 'POST') {
            $error = $this->intentar(function () use ($id) {
                $this->catalogo->guardarMedicamento($_POST, $id);
                $this->avisar($id ? 'Cambios guardados.' : 'Medicamento creado. Registra una entrada para darle stock.');
                $this->ir('/medicamentos');
            });
            if ($error === null) {
                return;
            }
            $datos = array_filter($_POST, 'is_string') + $datos;
        }
        $this->vista('formulario', [
            'titulo' => $id ? 'Editar medicamento' : 'Nuevo medicamento',
            'm' => $datos, 'error' => $error, 'categorias' => $this->catalogo->categorias(),
        ]);
    }

    /** Lotes de un medicamento y baja de unidades de un lote. */
    private function lotes(string $metodo, int $id): void
    {
        $error = null;
        if ($metodo === 'POST') {
            $error = $this->intentar(function () use ($id) {
                $this->inventario->registrar('baja', ['medicamento_id' => $id] + $_POST);
                $this->avisar('Baja registrada.');
                $this->ir("/medicamentos/$id/lotes");
            });
            if ($error === null) {
                return;
            }
        }
        $this->vista('lotes', [
            'titulo' => 'Lotes', 'error' => $error, 'datos' => array_filter($_POST, 'is_string'),
            'm' => $this->catalogo->medicamento($id), 'lotes' => $this->inventario->lotes($id),
        ]);
    }

    /** Formularios de entrada y de salida. */
    private function movimiento(string $metodo, string $tipo): void
    {
        $error = null;
        if ($metodo === 'POST') {
            $error = $this->intentar(function () use ($tipo) {
                $r = $this->inventario->registrar($tipo, $_POST);
                $lotes = array_map(fn($d) => "{$d['cantidad']} del lote {$d['numero_lote']}", $r['detalle']);
                $this->avisar(ucfirst($tipo) . ' registrada: ' . implode(', ', $lotes) . '.');
                $this->ir('/movimientos');
            });
            if ($error === null) {
                return;
            }
        }
        $this->vista($tipo, [
            'titulo' => "Registrar $tipo", 'error' => $error,
            'datos' => array_filter($metodo === 'POST' ? $_POST : $_GET, 'is_string'),
            'medicamentos' => array_filter($this->catalogo->medicamentos(), fn($m) => $m['activo']),
            'proveedores' => $tipo === 'entrada' ? $this->catalogo->proveedores() : [],
        ]);
    }

    private function historial(): void
    {
        $antesDe = filter_var($_GET['antes_de'] ?? null, FILTER_VALIDATE_INT, ['options' => ['min_range' => 1]]);
        $this->vista('movimientos', [
            'titulo' => 'Movimientos', 'movimientos' => $this->inventario->movimientos($antesDe ?: null),
        ]);
    }

    private function catalogos(string $metodo): void
    {
        $error = null;
        if ($metodo === 'POST') {
            $error = $this->intentar(function () {
                if ($this->campo('tipo') === 'categoria') {
                    $this->catalogo->crearCategoria($_POST);
                    $this->avisar('Categoría creada.');
                } else {
                    $this->catalogo->crearProveedor($_POST);
                    $this->avisar('Proveedor creado.');
                }
                $this->ir('/catalogos');
            });
            if ($error === null) {
                return;
            }
        }
        $this->vista('catalogos', [
            'titulo' => 'Catálogos', 'error' => $error, 'datos' => array_filter($_POST, 'is_string'),
            'categorias' => $this->catalogo->categorias(), 'proveedores' => $this->catalogo->proveedores(),
        ]);
    }

    /** Ejecuta una acción. Devuelve el mensaje si los datos no sirven, para mostrarlo en el mismo formulario. */
    private function intentar(callable $accion): ?string
    {
        try {
            $accion();
            return null;
        } catch (ErrorNegocio $error) {
            if (!in_array($error->getCode(), [409, 422, 503], true)) {
                throw $error;
            }
            http_response_code($error->getCode());
            return $error->getMessage();
        }
    }

    private function campo(string $nombre, ?array $origen = null): string
    {
        $valor = ($origen ?? $_POST)[$nombre] ?? '';
        return is_string($valor) ? $valor : '';
    }

    private function avisar(string $texto, string $tipo = 'ok'): void
    {
        $_SESSION['aviso'] = ['texto' => $texto, 'tipo' => $tipo];
    }

    private function ir(string $ruta): void
    {
        header("Location: $ruta", true, 303);
    }

    /** Dibuja una vista dentro de la plantilla común. */
    private function vista(string $nombre, array $datos): void
    {
        require_once __DIR__ . '/../Vistas/funciones.php';
        $aviso = $_SESSION['aviso'] ?? null;
        unset($_SESSION['aviso']);
        $gestor = isset($_SESSION['usuario']) && SesionServicio::esGestor($_SESSION['usuario']);
        extract($datos);
        ob_start();
        require __DIR__ . "/../Vistas/$nombre.php";
        $contenido = ob_get_clean();
        require __DIR__ . '/../Vistas/plantilla.php';
    }
}
