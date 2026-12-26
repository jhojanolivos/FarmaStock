-- MySQL 8.4. Ejecutar en una base vacía seleccionada, por ejemplo farmastock.
-- Los identificadores del catálogo son permanentes. Las fechas de operación están en UTC.
CREATE TABLE IF NOT EXISTS roles (
  id INT PRIMARY KEY,
  nombre VARCHAR(25) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS usuarios (
  id INT AUTO_INCREMENT PRIMARY KEY,
  nombre VARCHAR(100) NOT NULL,
  correo VARCHAR(160) NOT NULL UNIQUE,
  password_hash VARCHAR(100) NOT NULL,
  rol_id INT NOT NULL,
  activo INT NOT NULL DEFAULT 1 CHECK (activo IN (0,1)),
  version_token INT NOT NULL DEFAULT 1,
  FOREIGN KEY (rol_id) REFERENCES roles(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS categorias (
  id INT AUTO_INCREMENT PRIMARY KEY,
  nombre VARCHAR(80) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS proveedores (
  id INT AUTO_INCREMENT PRIMARY KEY,
  nit VARCHAR(25) NOT NULL UNIQUE,
  nombre VARCHAR(120) NOT NULL,
  telefono VARCHAR(30)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS medicamentos (
  id INT AUTO_INCREMENT PRIMARY KEY,
  codigo_barras VARCHAR(40) NOT NULL UNIQUE,
  nombre VARCHAR(120) NOT NULL,
  principio_activo VARCHAR(120) NOT NULL,
  concentracion VARCHAR(60) NOT NULL,
  presentacion VARCHAR(80) NOT NULL,
  categoria_id INT NOT NULL,
  stock_minimo INT NOT NULL DEFAULT 0 CHECK (stock_minimo >= 0),
  activo INT NOT NULL DEFAULT 1 CHECK (activo IN (0,1)),
  FOREIGN KEY (categoria_id) REFERENCES categorias(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS lotes (
  id INT AUTO_INCREMENT PRIMARY KEY,
  medicamento_id INT NOT NULL,
  numero_lote VARCHAR(60) NOT NULL,
  fecha_vencimiento DATE NOT NULL,
  cantidad INT NOT NULL DEFAULT 0 CHECK (cantidad >= 0),
  UNIQUE (medicamento_id, numero_lote),
  FOREIGN KEY (medicamento_id) REFERENCES medicamentos(id)
) ENGINE=InnoDB;

-- La entrada identifica al proveedor. El mismo lote puede llegar de varios proveedores.
CREATE TABLE IF NOT EXISTS operaciones (
  id INT AUTO_INCREMENT PRIMARY KEY,
  solicitud_id VARCHAR(36) NOT NULL UNIQUE,
  usuario_id INT NOT NULL,
  proveedor_id INT,
  tipo VARCHAR(10) NOT NULL CHECK (tipo IN ('ENTRADA','SALIDA','BAJA')),
  fecha DATETIME NOT NULL,
  motivo VARCHAR(200),
  huella VARCHAR(64) NOT NULL,
  CHECK ((tipo = 'ENTRADA' AND proveedor_id IS NOT NULL) OR
         (tipo <> 'ENTRADA' AND proveedor_id IS NULL)),
  FOREIGN KEY (usuario_id) REFERENCES usuarios(id),
  FOREIGN KEY (proveedor_id) REFERENCES proveedores(id)
) ENGINE=InnoDB;

-- Una salida puede distribuirse entre varios lotes. La cantidad siempre es positiva.
CREATE TABLE IF NOT EXISTS movimientos (
  id INT AUTO_INCREMENT PRIMARY KEY,
  operacion_id INT NOT NULL,
  lote_id INT NOT NULL,
  cantidad INT NOT NULL CHECK (cantidad > 0),
  saldo_lote INT NOT NULL CHECK (saldo_lote >= 0),
  UNIQUE (operacion_id, lote_id),
  FOREIGN KEY (operacion_id) REFERENCES operaciones(id),
  FOREIGN KEY (lote_id) REFERENCES lotes(id)
) ENGINE=InnoDB;
