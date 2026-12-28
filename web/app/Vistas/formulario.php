<h1><?= e($titulo) ?></h1>
<?= mostrarError($error) ?>
<form method="post" class="campos dos">
    <?= csrf() ?>
    <label class="ancho">Nombre <input name="nombre" maxlength="120" required value="<?= e($m['nombre'] ?? '') ?>"></label>
    <label>Código de barras <input name="codigo_barras" maxlength="40" required pattern="[a-zA-Z0-9._\/\-]+"
        title="Letras, números, puntos y guiones, sin espacios" value="<?= e($m['codigo_barras'] ?? '') ?>"></label>
    <label>Categoría
        <select name="categoria_id" required><?= opciones($categorias, fn($c) => $c['nombre'], $m['categoria_id'] ?? 0) ?></select>
    </label>
    <label>Principio activo <input name="principio_activo" maxlength="120" required value="<?= e($m['principio_activo'] ?? '') ?>"></label>
    <label>Concentración <input name="concentracion" maxlength="60" required placeholder="500 mg" value="<?= e($m['concentracion'] ?? '') ?>"></label>
    <label>Presentación <input name="presentacion" maxlength="80" required placeholder="Caja x 20 tabletas" value="<?= e($m['presentacion'] ?? '') ?>"></label>
    <label>Stock mínimo <input type="number" name="stock_minimo" min="0" required value="<?= e($m['stock_minimo'] ?? '') ?>"></label>
    <div class="botones ancho">
        <button class="boton">Guardar</button>
        <a href="/medicamentos">Cancelar</a>
    </div>
</form>
