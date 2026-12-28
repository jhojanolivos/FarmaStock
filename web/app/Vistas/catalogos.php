<h1>Catálogos</h1>
<?= mostrarError($error) ?>
<?php $tipo = $datos['tipo'] ?? '' ?>
<div class="columnas">
    <section>
        <h2>Proveedores</h2>
        <?php if ($gestor): $d = $tipo === 'proveedor' ? $datos : [] ?>
            <form method="post" action="/catalogos" class="campos fila">
                <?= csrf() ?><input type="hidden" name="tipo" value="proveedor">
                <label class="crece">Nombre <input name="nombre" maxlength="120" required value="<?= e($d['nombre'] ?? '') ?>"></label>
                <label class="medio">NIT <input name="nit" maxlength="25" required pattern="[a-zA-Z0-9._\/\-]+"
                    title="Letras, números, puntos y guiones, sin espacios" value="<?= e($d['nit'] ?? '') ?>"></label>
                <label class="medio">Teléfono (opcional) <input name="telefono" maxlength="30" value="<?= e($d['telefono'] ?? '') ?>"></label>
                <button class="boton">Agregar</button>
            </form>
        <?php endif ?>
        <?php if (!$proveedores): ?>
            <p class="vacio">Aún no hay proveedores.</p>
        <?php else: ?>
            <div class="tabla"><table>
                <thead><tr><th>Nombre</th><th>NIT</th><th>Teléfono</th></tr></thead>
                <tbody>
                <?php foreach ($proveedores as $p): ?>
                    <tr><td><?= e($p['nombre']) ?></td><td><?= e($p['nit']) ?></td><td><?= e($p['telefono']) ?></td></tr>
                <?php endforeach ?>
                </tbody>
            </table></div>
        <?php endif ?>
    </section>
    <section>
        <h2>Categorías</h2>
        <?php if ($gestor): $d = $tipo === 'categoria' ? $datos : [] ?>
            <form method="post" action="/catalogos" class="campos fila">
                <?= csrf() ?><input type="hidden" name="tipo" value="categoria">
                <label class="crece">Nombre <input name="nombre" maxlength="80" required value="<?= e($d['nombre'] ?? '') ?>"></label>
                <button class="boton">Agregar</button>
            </form>
        <?php endif ?>
        <div class="tabla"><table>
            <thead><tr><th>Nombre</th></tr></thead>
            <tbody>
            <?php foreach ($categorias as $c): ?><tr><td><?= e($c['nombre']) ?></td></tr><?php endforeach ?>
            </tbody>
        </table></div>
    </section>
</div>
