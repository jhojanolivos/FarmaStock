<div class="encabezado">
    <h1>Medicamentos</h1>
    <?php if ($gestor): ?><a class="boton" href="/medicamentos/nuevo">Nuevo medicamento</a><?php endif ?>
</div>
<form class="buscador" role="search">
    <input type="search" name="buscar" value="<?= e($buscar) ?>" placeholder="Nombre, código o categoría" aria-label="Buscar medicamentos">
    <button class="boton secundario">Buscar</button>
    <?php if ($buscar !== ''): ?><a href="/medicamentos">Ver todos</a><?php endif ?>
</form>

<?php if (!$medicamentos): ?>
    <p class="vacio"><?= $buscar !== '' ? 'Ningún medicamento coincide con la búsqueda.' : 'Aún no hay medicamentos.' ?></p>
<?php else: ?>
    <div class="tabla"><table>
        <thead><tr>
            <th>Medicamento</th><th>Código</th><th>Categoría</th>
            <th class="num">Disponible</th><th class="num">Vencido</th><th class="num">Mínimo</th><th></th>
        </tr></thead>
        <tbody>
        <?php foreach ($medicamentos as $m): ?>
            <tr>
                <td><?= e($m['nombre']) ?><?php if (!$m['activo']): ?> <span class="etiqueta gris">Inactivo</span><?php endif ?>
                    <small><?= e("{$m['principio_activo']} · {$m['concentracion']} · {$m['presentacion']}") ?></small></td>
                <td class="junto"><?= e($m['codigo_barras']) ?></td>
                <td><?= e($m['categoria']) ?></td>
                <td class="num">
                    <?php if ($m['activo'] && $m['disponible'] <= $m['stock_minimo']): ?><span class="etiqueta ambar">Bajo</span><?php endif ?>
                    <?= $m['disponible'] ?>
                </td>
                <td class="num"><?= $m['vencido'] ?></td>
                <td class="num"><?= $m['stock_minimo'] ?></td>
                <td class="acciones">
                    <a href="/medicamentos/<?= $m['id'] ?>/lotes">Lotes</a>
                    <?php if ($gestor): ?>
                        <a href="/medicamentos/<?= $m['id'] ?>/editar">Editar</a>
                        <form method="post" action="/medicamentos/<?= $m['id'] ?>/estado">
                            <?= csrf() ?>
                            <input type="hidden" name="activo" value="<?= $m['activo'] ? 0 : 1 ?>">
                            <button class="enlace <?= $m['activo'] ? 'peligro' : '' ?>"><?= $m['activo'] ? 'Desactivar' : 'Activar' ?></button>
                        </form>
                    <?php endif ?>
                </td>
            </tr>
        <?php endforeach ?>
        </tbody>
    </table></div>
<?php endif ?>
