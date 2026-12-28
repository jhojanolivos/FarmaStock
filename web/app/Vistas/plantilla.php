<!doctype html>
<html lang="es">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <title><?= e($titulo) ?> · FarmaStock</title>
    <link rel="icon" href="data:,">
    <link rel="stylesheet" href="/css/estilos.css">
</head>
<body>
<?php if (isset($_SESSION['usuario'])): ?>
    <header class="barra">
        <a class="marca" href="/">FarmaStock</a>
        <nav>
            <?php foreach (['Inicio' => '/', 'Medicamentos' => '/medicamentos', 'Movimientos' => '/movimientos', 'Catálogos' => '/catalogos'] as $texto => $enlace): ?>
                <a href="<?= $enlace ?>"<?= $titulo === $texto ? ' aria-current="page"' : '' ?>><?= $texto ?></a>
            <?php endforeach ?>
        </nav>
        <form method="post" action="/logout">
            <?= csrf() ?>
            <span><?= e($_SESSION['usuario']['nombre']) ?></span>
            <button class="enlace">Salir</button>
        </form>
    </header>
<?php endif ?>
<main>
    <?php if ($aviso): ?>
        <p class="aviso <?= e($aviso['tipo']) ?>" role="status"><?= e($aviso['texto']) ?></p>
    <?php endif ?>
    <?= $contenido ?>
</main>
</body>
</html>
