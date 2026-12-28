# Diagramas arquitectónicos

Sistema **cliente-servidor**: la web, el escritorio y el móvil son clientes de una sola API REST (FarmaStock), que es la única que habla con MySQL. Cada diagrama está también como imagen PNG en esta carpeta.

La app móvil aparece como cliente previsto de la API.

## 1. Componentes

```mermaid
flowchart TD
    NAV[Navegador] -->|HTML| ENT
    subgraph WEB[Sitio web en PHP]
        ENT[index.php: entrada única] --> CON[WebControlador]
        CON --> VIS[Vistas HTML]
        CON --> SES[SesionServicio]
        CON --> CAT[CatalogoServicio]
        CON --> INV[InventarioServicio]
        SES --> CLI[ClienteApi]
        CAT --> CLI
        INV --> CLI
    end
    ESC[App de escritorio en C#]
    MOV[App móvil]
    CLI -->|JSON y token| API
    ESC -->|JSON y token| API
    MOV -->|JSON y token| API
    API[API FarmaStock en Node.js: reglas de negocio] --> BD[(MySQL)]
```

## 2. Despliegue

```mermaid
flowchart LR
    subgraph PC[Computador]
        NAV[Navegador]
        WEB[Sitio web PHP, puerto 8000]
        EXE[FarmaStock.exe]
        API[API Node.js, puerto 3000]
        SQL[(MySQL, puerto 33306)]
    end
    subgraph CEL[Emulador o celular]
        APK[App móvil]
    end
    NAV -->|HTTP| WEB
    WEB -->|HTTP y JSON| API
    EXE -->|HTTP y JSON| API
    APK -->|HTTP y JSON| API
    API --> SQL
```

## 3. Secuencia: registrar una salida desde la web

```mermaid
sequenceDiagram
    actor U as Usuario
    participant C as WebControlador
    participant S as InventarioServicio
    participant K as ClienteApi
    participant A as API FarmaStock
    participant B as MySQL
    U->>C: Salida de 8 unidades
    C->>S: registrar(salida, datos)
    S->>S: Convertir los datos
    S->>K: POST /salidas
    K->>A: JSON y token
    A->>B: Iniciar transacción y bloquear lotes
    alt Hay stock vigente suficiente
        A->>B: Descontar primero del lote que vence antes
        A->>B: Confirmar (COMMIT)
        A-->>K: 201 con el detalle por lote
        K-->>C: Detalle
        C-->>U: Salida registrada
    else Stock insuficiente
        A->>B: Deshacer (ROLLBACK)
        A-->>K: 409
        K-->>C: ErrorNegocio
        C-->>U: Existencias vigentes insuficientes
    end
```

## 4. Base de datos

El esquema pertenece a la API: `database/schema.sql` del repositorio [FarmaStock](https://github.com/jhojanolivos/FarmaStock).

```mermaid
erDiagram
    roles ||--o{ usuarios : agrupa
    categorias ||--o{ medicamentos : clasifica
    medicamentos ||--o{ lotes : tiene
    usuarios ||--o{ operaciones : registra
    proveedores |o--o{ operaciones : suministra
    operaciones ||--o{ movimientos : contiene
    lotes ||--o{ movimientos : cambia
    roles {
        int id PK
        varchar nombre
    }
    usuarios {
        int id PK
        varchar nombre
        varchar correo
        varchar password_hash
        int rol_id FK
        int activo
        int version_token
    }
    categorias {
        int id PK
        varchar nombre
    }
    proveedores {
        int id PK
        varchar nit
        varchar nombre
        varchar telefono
    }
    medicamentos {
        int id PK
        varchar codigo_barras
        varchar nombre
        varchar principio_activo
        varchar concentracion
        varchar presentacion
        int categoria_id FK
        int stock_minimo
        int activo
    }
    lotes {
        int id PK
        int medicamento_id FK
        varchar numero_lote
        date fecha_vencimiento
        int cantidad
    }
    operaciones {
        int id PK
        varchar solicitud_id
        int usuario_id FK
        int proveedor_id FK
        varchar tipo
        datetime fecha
        varchar motivo
        varchar huella
    }
    movimientos {
        int id PK
        int operacion_id FK
        int lote_id FK
        int cantidad
        int saldo_lote
    }
```
