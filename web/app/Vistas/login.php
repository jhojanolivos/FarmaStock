<section class="login">
    <h1>FarmaStock</h1>
    <?= mostrarError($error) ?>
    <form method="post" action="/login" class="campos">
        <?= csrf() ?>
        <label>Correo <input name="correo" type="email" autocomplete="username" required autofocus value="<?= e($correo) ?>"></label>
        <label>Contraseña <input name="clave" type="password" autocomplete="current-password" required></label>
        <button class="boton">Entrar</button>
    </form>
</section>
