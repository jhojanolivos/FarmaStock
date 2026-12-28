# FarmaStock: sitio web

Sitio web del Proyecto ACA de Arquitectura de Software. Permite administrar medicamentos, registrar entradas, salidas y bajas, y ver alertas de stock bajo y de vencimiento.

No tiene base de datos propia: usa la API de la carpeta [`backend`](../backend), la misma de la app de escritorio. Lo que se registra en un entorno aparece en los demás.

**Tecnologías:** PHP 8.1 o superior sin framework, HTML y CSS. La API usa Node.js y MySQL.

## Ejecución en Windows

1. **Enciende la API.** Abre la carpeta `backend` de este repositorio y haz doble clic en `iniciar-mysql.cmd`. La primera vez necesita internet y tarda más, porque descarga MySQL. Deja esa ventana abierta. Guarda el proyecto en una carpeta de ruta corta, por ejemplo `C:\FarmaStock`.
2. **Enciende el sitio.** Haz doble clic en `iniciar.bat`. También puedes usar este comando desde la carpeta del sitio:

   ```powershell
   php -S 127.0.0.1:8000 -t public public/index.php
   ```

3. Abre <http://127.0.0.1:8000> y entra con el correo y la clave que la API dejó en `backend/acceso-mysql.local`. Son los mismos de la app de escritorio.

**Primer uso:** crea un proveedor en Catálogos, luego un medicamento y después registra una entrada para darle stock.

Si la API está en otra dirección, define la variable de entorno `FARMASTOCK_API` o cambia `config/api.php`.

El servidor integrado de PHP sirve para desarrollo y para la demostración, no para publicar el sitio en internet.

## Arquitectura

Es un cliente web por capas dentro de un sistema cliente-servidor. Los diagramas de componentes, despliegue, secuencia y base de datos están en [`diagramas/`](diagramas/README.md).

| Carpeta | Capa | Qué hace |
|---|---|---|
| `public/` | Entrada | `index.php` recibe todas las peticiones; `css/` tiene los estilos |
| `app/Vistas/` | Presentación | Páginas HTML |
| `app/Controladores/` | Controlador | Recibe la petición, llama a los servicios y elige la vista |
| `app/Servicios/` | Servicios | Sesión, catálogos e inventario; preparan los datos para la API |
| `app/Nucleo/` | Comunicación | `ClienteApi` habla con la API; `ErrorNegocio` transporta sus errores |
| `config/` | Configuración | Dirección de la API |

### Decisiones principales

- Las reglas de stock están en la API, una sola vez para los tres entornos. La web muestra el resultado o el motivo del rechazo.
- Las salidas descuentan primero del lote que vence antes (FEFO).
- El token de la API se guarda en la sesión de PHP y nunca llega al navegador. Dura 2 horas.
- Cada formulario de inventario lleva un identificador único: si se envía dos veces, se registra una sola vez.
- Los formularios tienen protección CSRF y los textos se escapan para evitar XSS.
- El auxiliar consulta y registra entradas y salidas. El farmacéutico y el administrador también editan medicamentos y catálogos, y dan de baja unidades.
- Los usuarios y el cambio de clave se administran desde la app de escritorio.
