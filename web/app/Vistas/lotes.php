<h1><?= e("{$m['nombre']} {$m['concentracion']}") ?></h1>
<p><?= e($m['presentacion']) ?>. Disponible: <strong><?= $m['disponible'] ?></strong>.
    <a href="/medicamentos">Volver a medicamentos</a></p>
<?= mostrarError($error) ?>

<?php if (!$lotes): ?>
    <p class="vacio">Aún no hay lotes. <a href="/entradas?medicamento_id=<?= $m['id'] ?>">Registrar una entrada</a></p>
<?php else: ?>
    <div class="tabla"><table>
        <thead><tr><th>Lote</th><th>Vence</th><th class="num">Unidades</th></tr></thead>
        <tbody>
        <?php foreach ($lotes as $l): ?>
            <tr>
                <td><?= e($l['numero_lote']) ?></td>
                <td><?= fecha($l['fecha_vencimiento']) ?> <?= etiquetaVencimiento($l['fecha_vencimiento']) ?></td>
                <td class="num"><?= $l['cantidad'] ?></td>
            </tr>
        <?php endforeach ?>
        </tbody>
    </table></div>

    <?php $conUnidades = array_filter($lotes, fn($l) => $l['cantidad'] > 0) ?>
    <?php if ($gestor && $conUnidades): ?>
        <h2>Dar de baja unidades vencidas, dañadas o faltantes</h2>
        <form method="post" class="campos fila">
            <?= csrf() . solicitud($datos) ?>
            <label class="crece">Lote
                <select name="lote_id" required><?= opciones($conUnidades, fn($l) => "{$l['numero_lote']} · hay {$l['cantidad']}", $datos['lote_id'] ?? 0) ?></select>
            </label>
            <label class="corto">Cantidad <input type="number" name="cantidad" min="1" required value="<?= e($datos['cantidad'] ?? '') ?>"></label>
            <label class="crece">Motivo <input name="motivo" maxlength="200" required value="<?= e($datos['motivo'] ?? '') ?>"></label>
            <button class="boton">Dar de baja</button>
        </form>
    <?php endif ?>
<?php endif ?>
