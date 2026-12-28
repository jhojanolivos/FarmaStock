<h1>Inicio</h1>
<dl class="resumen">
    <div><dt>Medicamentos activos</dt><dd><?= $resumen['medicamentos_activos'] ?></dd></div>
    <div><dt>Unidades disponibles</dt><dd><?= $resumen['unidades_disponibles'] ?></dd></div>
    <div><dt>Con stock bajo</dt><dd><?= $resumen['stock_bajo'] ?></dd></div>
    <div><dt>Lotes vencidos o por vencer</dt><dd><?= $resumen['lotes_vencidos'] + $resumen['lotes_proximos'] ?></dd></div>
</dl>

<div class="columnas">
    <section>
        <h2>Stock bajo</h2>
        <?php if (!$alertas['stock_bajo']): ?>
            <p class="vacio">Todo está por encima del mínimo.</p>
        <?php else: ?>
            <div class="tabla"><table>
                <thead><tr><th>Medicamento</th><th class="num">Disponible</th><th class="num">Mínimo</th><th></th></tr></thead>
                <tbody>
                <?php foreach ($alertas['stock_bajo'] as $m): ?>
                    <tr>
                        <td><?= e($m['nombre']) ?><small><?= e("{$m['concentracion']} · {$m['presentacion']}") ?></small></td>
                        <td class="num"><strong><?= $m['disponible'] ?></strong></td>
                        <td class="num"><?= $m['stock_minimo'] ?></td>
                        <td><a href="/entradas?medicamento_id=<?= $m['id'] ?>">Reponer</a></td>
                    </tr>
                <?php endforeach ?>
                </tbody>
            </table></div>
        <?php endif ?>
    </section>
    <section>
        <h2>Vencidos o por vencer en 30 días</h2>
        <?php $lotes = array_merge($alertas['vencidos'], $alertas['proximos']) ?>
        <?php if (!$lotes): ?>
            <p class="vacio">No hay lotes próximos a vencer.</p>
        <?php else: ?>
            <div class="tabla"><table>
                <thead><tr><th>Medicamento</th><th>Vence</th><th class="num">Unidades</th></tr></thead>
                <tbody>
                <?php foreach ($lotes as $l): ?>
                    <tr>
                        <td><a href="/medicamentos/<?= $l['medicamento_id'] ?>/lotes"><?= e($l['nombre']) ?></a><small>Lote <?= e($l['numero_lote']) ?></small></td>
                        <td><?= fecha($l['fecha_vencimiento']) ?> <?= etiquetaVencimiento($l['fecha_vencimiento']) ?></td>
                        <td class="num"><?= $l['cantidad'] ?></td>
                    </tr>
                <?php endforeach ?>
                </tbody>
            </table></div>
        <?php endif ?>
    </section>
</div>
