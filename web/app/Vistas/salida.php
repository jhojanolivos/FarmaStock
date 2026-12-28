<h1>Registrar salida</h1>
<?= mostrarError($error) ?>
<form method="post" action="/salidas" class="campos dos">
    <?= csrf() . solicitud($datos) ?>
    <label class="ancho">Medicamento
        <select name="medicamento_id" required><?= opciones($medicamentos, fn($m) => "{$m['nombre']} {$m['concentracion']} · {$m['presentacion']} · hay {$m['disponible']}", $datos['medicamento_id'] ?? 0) ?></select>
    </label>
    <label>Cantidad <input type="number" name="cantidad" min="1" max="1000000" required value="<?= e($datos['cantidad'] ?? '') ?>"></label>
    <label>Motivo (opcional) <input name="motivo" maxlength="200" value="<?= e($datos['motivo'] ?? '') ?>"></label>
    <p class="nota ancho">Se descuenta primero del lote que vence antes.</p>
    <div class="botones ancho">
        <button class="boton">Registrar salida</button>
        <a href="/movimientos">Cancelar</a>
    </div>
</form>
