<h1>Registrar entrada</h1>
<?= mostrarError($error) ?>
<?php if (!$proveedores): ?>
    <p class="aviso error">Primero hay que crear un proveedor en <a href="/catalogos">Catálogos</a>.</p>
<?php endif ?>
<form method="post" action="/entradas" class="campos dos">
    <?= csrf() . solicitud($datos) ?>
    <label class="ancho">Medicamento
        <select name="medicamento_id" required><?= opciones($medicamentos, fn($m) => "{$m['nombre']} {$m['concentracion']} · {$m['presentacion']} · hay {$m['disponible']}", $datos['medicamento_id'] ?? 0) ?></select>
    </label>
    <label>Proveedor
        <select name="proveedor_id" required><?= opciones($proveedores, fn($p) => $p['nombre'], $datos['proveedor_id'] ?? 0) ?></select>
    </label>
    <label>Cantidad <input type="number" name="cantidad" min="1" max="1000000" required value="<?= e($datos['cantidad'] ?? '') ?>"></label>
    <label>Lote <input name="numero_lote" maxlength="60" required pattern="[a-zA-Z0-9._\/\-]+"
        title="Letras, números, puntos y guiones, sin espacios" value="<?= e($datos['numero_lote'] ?? '') ?>"></label>
    <label>Fecha de vencimiento <input type="date" name="fecha_vencimiento" min="<?= date('Y-m-d') ?>" required value="<?= e($datos['fecha_vencimiento'] ?? '') ?>"></label>
    <div class="botones ancho">
        <button class="boton">Registrar entrada</button>
        <a href="/movimientos">Cancelar</a>
    </div>
</form>
