<div class="encabezado">
    <h1>Movimientos</h1>
    <div class="botones">
        <a class="boton" href="/entradas">Registrar entrada</a>
        <a class="boton secundario" href="/salidas">Registrar salida</a>
    </div>
</div>
<?php if (!$movimientos): ?>
    <p class="vacio">No hay movimientos para mostrar.</p>
<?php else: ?>
    <div class="tabla"><table>
        <thead><tr>
            <th>Fecha</th><th>Medicamento</th><th>Tipo</th><th class="num">Cantidad</th>
            <th class="num">Saldo del lote</th><th>Motivo</th><th>Responsable</th>
        </tr></thead>
        <tbody>
        <?php foreach ($movimientos as $v): ?>
            <tr>
                <td><?= fechaHora($v['fecha']) ?></td>
                <td><?= e($v['medicamento']) ?><small>Lote <?= e($v['numero_lote']) ?></small></td>
                <td><?= e(ucfirst(strtolower($v['tipo']))) ?></td>
                <td class="num"><?= ($v['tipo'] === 'ENTRADA' ? '+' : '−') . $v['cantidad'] ?></td>
                <td class="num"><?= $v['saldo_lote'] ?></td>
                <td><?= e($v['motivo']) ?></td>
                <td><?= e($v['responsable']) ?></td>
            </tr>
        <?php endforeach ?>
        </tbody>
    </table></div>
    <?php if (count($movimientos) === 100): ?>
        <p><a href="/movimientos?antes_de=<?= end($movimientos)['id'] ?>">Ver anteriores</a></p>
    <?php endif ?>
<?php endif ?>
