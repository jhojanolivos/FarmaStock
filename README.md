# FarmaStock | Base de datos y API

Primera etapa del ACA de Arquitectura de Software · CUN. La API centraliza el inventario de una farmacia en una sola sede. Las aplicaciones web, Windows y Android consumirán el mismo servicio. Esta entrega contiene el backend y la base de datos. Las interfaces de usuario corresponden a la siguiente etapa.

## Sitio web

El sitio web está en la carpeta [web](web/README.md). Usa la misma API y la misma base de datos que la aplicación de escritorio. Necesita PHP 8.1 o superior, con el comando `php` disponible en el PATH.

1. Enciende la API con **backend/iniciar-mysql.cmd** y deja esa ventana abierta.
2. Opcional: para cargar productos de prueba en una instalación vacía, abre otra consola en la carpeta **backend** y ejecuta `node scripts/inventario-prueba.js`.
3. Haz doble clic en **web/iniciar.bat** y abre [el sitio web](http://127.0.0.1:8000).
4. Entra con el correo y la clave de **backend/acceso-mysql.local**. Ese archivo se crea en cada equipo la primera vez que se enciende la API.

Los diagramas de componentes, despliegue, secuencia y base de datos están en [web/diagramas](web/diagramas/README.md).

## 1. Arranque en Windows x64

En el equipo de desarrollo ya se prepararon MySQL y las dependencias. Para una copia nueva, extrae el ZIP completo en una carpeta con permisos de escritura. Usa Node.js con npm (se probó Node 20.19.4 para MySQL, se recomienda Node 24 para disponer también del modo SQLite). La primera ejecución en un equipo nuevo necesita internet, curl.exe, tar.exe y los componentes de ejecución de Visual C++ compatibles con el servidor.

1. Abre la carpeta **backend** y haz doble clic en **iniciar-mysql.cmd**. También puedes utilizar PowerShell desde la raíz del proyecto.

   ```powershell
   Set-Location .\backend
   .\iniciar-mysql.cmd
   ```

2. Espera el mensaje de inicio. Abre [el estado de la API](http://127.0.0.1:3000/api/health). Debe aparecer un JSON con estado ok y motor mysql. Es un servicio de datos, todavía sin interfaz gráfica.
3. En **backend/acceso-mysql.local** encontrarás el correo y la clave aleatoria para el primer acceso. El archivo solo se crea cuando la tabla de usuarios está vacía. El correo predeterminado es admin@farmastock.test. Cambia la clave con PUT /api/auth/password y elimina el archivo de acceso tras guardarla de forma privada.
4. Mantén la consola abierta mientras utilizas la API. Pulsa Enter en esa consola para detener los dos procesos. Al volver a abrir el iniciador se conservan los datos.
5. Para consultar las tablas en MySQL Workbench, deja la consola abierta y usa la conexión TCP a 127.0.0.1, puerto 33306, base farmastock, usuario farmastock_app y la clave DB_PASSWORD del archivo privado backend/.env. No uses las credenciales del administrador de la aplicación para entrar a MySQL.

El iniciador descarga la [distribución oficial de MySQL Community 8.4 para Windows](https://dev.mysql.com/downloads/mysql/8.4.html?os=3) en una instalación nueva, comprueba el SHA-256 y la descomprime en .mysql. Los archivos persistentes se guardan en mysql-datos. No se instala un servicio del sistema. Al cambiar de computador, conserva el archivo .env junto con los datos originales de forma privada o realiza una exportación y restauración controlada. Conserva copias de respaldo antes de modificar los datos.

## 2. Demostración en Postman

Usa una base de demostración. La colección crea datos persistentes con identificadores de prueba.

1. En Postman importa **backend/FarmaStock.postman_collection.json**.
2. Crea y selecciona un entorno local de Postman. Añade la variable **password** con la clave inicial como valor privado. Si modificaste el correo predeterminado, cambia también la variable **correo**. Evita compartir o sincronizar secretos.
3. Ejecuta las solicitudes 01 a 10 en orden. La segunda guarda el token temporal en el entorno. La colección recuerda los identificadores del proveedor y el medicamento.
4. Comprueba el resultado. Se reciben 20 cajas del lote LARGO y 5 del CORTO. La salida de 8 consume primero las 5 de CORTO y luego 3 de LARGO. El inventario queda en **17 cajas**. En el historial se ven cuatro movimientos de lote para tres operaciones.
5. Cada ejecución completa crea otro producto de prueba. Para reintentar una operación real conserva el mismo UUID de solicitud. El argumento dinámico de Postman genera un UUID nuevo en cada envío.

### Inicio de sesión desde PowerShell

Con el servidor activo, abre otra consola y ejecuta estos comandos. La contraseña se introduce en el diálogo de credenciales.

```powershell
$api = 'http://127.0.0.1:3000/api'
$cred = Get-Credential -UserName 'admin@farmastock.test' -Message 'Acceso a FarmaStock'
$cuerpo = @{ correo = $cred.UserName; password = $cred.GetNetworkCredential().Password } | ConvertTo-Json
$sesion = Invoke-RestMethod "$api/auth/login" -Method Post -ContentType 'application/json' -Body $cuerpo
$cabeceras = @{ Authorization = "Bearer $($sesion.token)" }
Invoke-RestMethod "$api/dashboard" -Headers $cabeceras
Invoke-RestMethod "$api/inventario" -Headers $cabeceras
```

## 3. Estructura para el capítulo 2

**Modelo C4, vista de contenedores propuesta.** Los clientes web, de escritorio y móvil llaman a la API REST. El backend Node.js y Express consulta MySQL mediante mysql2. Los clientes no deben recibir credenciales de MySQL. En esta etapa están implementados la API y el almacenamiento.

**Estilo cliente-servidor con un monolito modular.** Los tres clientes compartirán el contrato JSON, la validación y las reglas de inventario. Centralizar las operaciones facilita la trazabilidad. Si el servidor deja de funcionar, los clientes no podrán registrar movimientos hasta reconectarse.

| Componente | Responsabilidad |
|---|---|
| database/schema.sql y catalogos.sql | Ocho tablas InnoDB, claves, restricciones y catálogos iniciales |
| backend/src/server.js y config.js | Inicio, configuración y cierre |
| backend/src/app.js | Rutas HTTP, permisos, catálogos, consultas y errores |
| backend/src/validation.js | Tipos, rangos y campos admitidos con Zod |
| backend/src/auth.js | Autenticación, bcrypt, JWT de dos horas, roles y revocación |
| backend/src/inventory.js | Entradas, salidas FEFO, bajas, existencias y alertas |
| backend/src/db.js | Conexiones, transacciones y adaptación para pruebas con SQLite |
| backend/test/api.test.js | Pruebas HTTP con datos independientes |

**Relaciones.** Un rol agrupa usuarios. Una categoría clasifica medicamentos. Un medicamento tiene varios lotes. Cada operación registra su responsable y, cuando se trata de una entrada, su proveedor. Cada movimiento une una operación con un lote y conserva el saldo resultante. Así se puede recibir un mismo lote desde proveedores distintos.

**Reglas.** Se trabaja en unidades enteras de una presentación definida por producto. No se convierten cajas en tabletas automáticamente. La fecha operativa corresponde a Bogotá. El día de vencimiento se considera incluido en la vigencia para esta demostración. Las fechas de los eventos se guardan en UTC. Al retirar unidades se bloquea el medicamento en MySQL, se toman los lotes vigentes por orden de vencimiento y se confirma toda la operación o se deshace por completo. El inventario distingue stock físico, vencido y disponible. El stock de productos inactivos queda fuera del disponible. La baja exige lote y motivo.

## 4. Contrato de la API

Base local `http://127.0.0.1:3000/api`. Envía JSON y, salvo en salud e inicio de sesión, la cabecera `Authorization: Bearer <token>`. Los roles son administrador (1), farmacéutico (2) y auxiliar (3). En la tabla, gestión incluye los roles 1 y 2.

| Método y ruta relativa | Permiso | Uso |
|---|---|---|
| GET /health | Público | Verificar servicio y motor |
| POST /auth/login | Público | correo, password |
| GET /auth/me | Todos | Usuario de la sesión |
| PUT /auth/password | Todos | actual, nueva (mínimo 12 caracteres y máximo 72 bytes). Invalida sesiones |
| GET /roles y GET /usuarios | Administrador | Listar roles y usuarios |
| POST /usuarios | Administrador | nombre, correo, password, rol_id |
| PATCH /usuarios/:id/estado | Administrador | activo de tipo booleano |
| GET /categorias, /proveedores, /medicamentos | Todos | Listar catálogos |
| POST /categorias y PUT /categorias/:id | Gestión | nombre |
| POST /proveedores y PUT /proveedores/:id | Gestión | nombre, nit, telefono opcional |
| POST /medicamentos y PUT /medicamentos/:id | Gestión | codigo_barras, nombre, principio_activo, concentracion, presentacion, categoria_id, stock_minimo |
| PATCH /medicamentos/:id/estado | Gestión | activo de tipo booleano |
| GET /inventario y GET /dashboard | Todos | Existencias y resumen |
| GET /lotes | Todos | Filtro opcional medicamento_id |
| POST /entradas | Todos | Campos comunes, proveedor_id, numero_lote, fecha_vencimiento en AAAA-MM-DD |
| POST /salidas | Todos | Campos comunes y motivo opcional |
| POST /bajas | Gestión | Campos comunes, lote_id y motivo obligatorio |
| GET /movimientos | Todos | Últimos 100 movimientos. Filtros medicamento_id y antes_de (id de movimiento) |
| GET /alertas | Todos | Parámetro dias entre 0 y 365, por defecto 30 |

Campos comunes de escritura de inventario: medicamento_id, cantidad entera positiva y solicitud_id (UUID único generado por el cliente). Para un reintento de red, usa exactamente el mismo cuerpo y usuario. Una operación nueva devuelve 201, una repetición devuelve 200 sin alterar el inventario. Un UUID reutilizado con datos distintos devuelve 409. También se usa 409 para stock insuficiente, 422 para datos inválidos, 401 para sesión inválida y 403 para permisos insuficientes.

## 5. Pruebas y alternativas

Desde backend y con la API detenida, usa **.\iniciar-mysql.cmd --test**. Se crea una base de prueba con nombre aleatorio, se ejecutan diez escenarios HTTP con la cuenta de aplicación y al finalizar se elimina exclusivamente la base de prueba. El inventario de trabajo se conserva. Se prueban autenticación, catálogos, permisos, validaciones, reintentos, FEFO, reversión, concurrencia, vencimientos y revocación de sesiones.

**SQLite opcional.** Con Node 24 ejecuta npm test para las pruebas en memoria o abre iniciar-local.cmd para una base persistente independiente. Sus archivos son farmastock.sqlite y acceso-sqlite.local. La información de SQLite y MySQL no se sincroniza. Para las tres aplicaciones usa una sola instancia de la API con MySQL.

**Docker Compose opcional.** En una copia limpia, con Docker Desktop activo, ejecuta npm ci, npm run setup y npm start dentro de backend. El servicio db usa un volumen propio. Para detenerlo ejecuta docker compose stop. Evita alternar instalaciones en el mismo directorio porque comparten puerto y configuración. Para un servidor MySQL externo ya aprovisionado, configura .env a partir de .env.example con valores privados, una base vacía y un usuario con SELECT, INSERT, UPDATE, CREATE y REFERENCES. Ejecuta npm run setup -- --externo y npm start. DB_PUBLIC_KEY admite la ruta a la clave pública del servidor. El despliegue remoto exige configurar transporte seguro antes de utilizarlo.

## 6. Alcance y entrega

La API escucha en 127.0.0.1. Un celular externo todavía no puede conectarse. En la siguiente etapa se definirá una URL HTTPS accesible para los tres clientes y se autorizarán sus orígenes en CORS_ORIGINS. El puerto de MySQL permanece privado. Esta versión académica requiere validación operativa, copias de seguridad, auditoría y revisión de reglas de la farmacia antes de utilizarse con datos reales.

Comparte el ZIP de fuentes o usa Git respetando .gitignore. Excluye .env, *.local, mysql-datos, .mysql, bases SQLite, claves y dependencias instaladas. El ZIP incluye los scripts, el código, la colección de Postman y esta guía. Los ejecutables de escritorio y móvil, el sitio web y la sustentación aún quedan pendientes para el ACA.
