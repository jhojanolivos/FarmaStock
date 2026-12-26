# FarmaStock para Windows

Cliente de escritorio para el inventario de una farmacia. El ejecutable usa la API REST del proyecto y no almacena inventarios ni contraseñas en el equipo cliente. El servidor conserva los registros en MySQL.

## Abrir la aplicación

1. En Windows de 64 bits con .NET Framework 4.8, abre **FarmaStock.exe**. El programa puede ejecutarse sin instalar componentes adicionales de interfaz.
2. Si ves **Servidor conectado · MySQL**, escribe tu correo y contraseña. Si el servidor local está apagado, ejecuta **iniciar-mysql.cmd** en la carpeta backend del proyecto, mantén abierta esa consola y pulsa **Verificar**. El servidor y sus datos se distribuyen por separado.
3. Para la primera sesión usa el correo y la contraseña generados en el archivo privado **backend/acceso-mysql.local** del equipo servidor. Cambia la clave en **Mi cuenta** y elimina ese archivo cuando ya no lo necesites. Al cambiar la contraseña tendrás que entrar de nuevo.
4. Usa **Mi cuenta → Cerrar sesión** para cambiar de usuario. Cerrar el programa tampoco mantiene la sesión abierta.

## Registrar existencias por primera vez

| Paso | Acción |
|---|---|
| 1 | En Catálogos, selecciona Nuevo proveedor. Guarda su nombre y NIT. El teléfono es opcional. |
| 2 | Revisa las categorías en Catálogos → Categorías y añade las que necesites. |
| 3 | En Inventario, selecciona Nuevo medicamento y completa nombre, código, principio activo, concentración, presentación, categoría y stock mínimo. |
| 4 | Selecciona el producto y pulsa Entrada. Elige el proveedor, identifica el lote e ingresa la fecha DD/MM/AAAA y las unidades recibidas. |
| 5 | Consulta Ver lotes para revisar cantidades y fechas. Usa Salida para retirar unidades. Revisa el reparto previsto por vencimiento antes de confirmar. |
| 6 | En Movimientos, comprueba cada lote afectado, la cantidad, el saldo y el responsable. En Alertas, revisa vencidos, vencimientos en 30 días y stock bajo. |

Trabaja siempre con unidades de la presentación registrada. El sistema no convierte cajas en tabletas. El servidor determina el reparto final, priorizando el lote vigente de vencimiento más próximo (FEFO). Una baja es un retiro de un lote específico con motivo obligatorio. Usa Ver lotes → Dar de baja para registrar faltantes, deterioro o vencimiento.

**Permisos.** El auxiliar consulta y registra entradas y salidas. El farmacéutico y el administrador también editan los catálogos, dan de baja unidades, cambian el estado de medicamentos y exportan tablas. Solo el administrador gestiona usuarios. Para desactivar o reactivar un medicamento entra en Editar. Los registros existentes se conservan.

## Consulta y teclado

La búsqueda admite varias palabras y omite tildes. Escribe el nombre, código o principio activo del medicamento. Combina el texto con el selector de estado. Para ordenar, pulsa el encabezado de una columna. En Movimientos se cargan los 100 registros más recientes y puedes solicitar bloques anteriores. Buscar y Exportar CSV operan sobre las filas cargadas y filtradas. El CSV usa punto y coma y UTF-8. Importa los códigos como texto en Excel para conservar los ceros iniciales.

| Atajo | Acción |
|---|---|
| Ctrl + F | Buscar |
| Ctrl + N | Crear un registro si el perfil lo permite |
| Enter en el buscador | Pasar a la tabla |
| Enter en un medicamento | Ver lotes |
| Ctrl + Enter | Confirmar el formulario |
| Esc | Cancelar un formulario o limpiar el texto de búsqueda |
| F5 | Volver a consultar la tabla |
| Ctrl + L | Cerrar sesión |

El inventario comprueba cambios cada 30 segundos con la ventana activa. Si estás usando la tabla o los filtros y hay cambios, pulsa F5 para aplicarlos. Los demás listados se consultan al abrirlos o actualizarlos. Si se pierde la conexión al enviar una operación, usa **Reintentar operación** en ese mismo formulario. Así se conserva el identificador de la solicitud. Si cierras la ventana, revisa el historial antes de repetirla.

## Conexión y arquitectura

El cliente usa por defecto http://127.0.0.1:3000/api. Para otro servidor define la variable de entorno FARMASTOCK_API antes de abrir la aplicación. Se requiere HTTPS fuera del equipo local y un certificado válido. No se aceptan redirecciones ni credenciales incrustadas en la dirección. El cliente no necesita la contraseña de MySQL. Si la API no está disponible no es posible operar sin conexión.

| Módulo | Responsabilidad |
|---|---|
| src/Desk.cs | Ventana, navegación, sesión, atajos y actualización |
| src/Acceso.xaml y src/Tema.xaml | Composición visual, tipografía y estilos de controles |
| src/Api.cs | Transporte HTTP, sesión JWT en memoria y respuestas JSON |
| src/Ledger.cs y src/Views.cs | Tablas, búsquedas, filtros, ordenamiento y exportación |
| src/Forms.cs | Edición de catálogos, usuarios y cuenta |
| src/Moves.cs y src/Rules.cs | Validaciones, vista previa FEFO y reintentos de movimientos |

Para las futuras aplicaciones se pueden reutilizar el contrato de la API, las decisiones de interacción y la identidad visual. WPF es específico de Windows. Las reglas de stock y los permisos definitivos se ejecutan en el servidor.

## Compilación y pruebas

Desde esta carpeta ejecuta **compilar.cmd**. Usa el compilador de .NET Framework de Windows y genera el ejecutable y las utilidades de prueba en build. No usa NuGet ni componentes web. Para repetir las comprobaciones, ubica escritorio y backend como carpetas hermanas dentro de FarmaStock. Requiere Node.js 24 y las dependencias instaladas del backend.

```powershell
.\compilar.cmd
node .\tests\probar.mjs
```

La prueba ejecuta el backend en un puerto local temporal con SQLite en memoria. Prueba los controles WPF, los tres roles y el recorrido de existencias. Los registros de prueba desaparecen al terminar. Las capturas de prueba quedan solo en build. El ejecutable de uso normal no tiene usuarios ni productos predefinidos.

Este programa académico no está firmado digitalmente. Windows puede solicitar confirmación al abrir una copia descargada. Comprueba la procedencia del ejecutable antes de usarlo. No publiques credenciales, archivos .local ni datos de la farmacia.
