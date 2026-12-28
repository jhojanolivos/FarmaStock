<?php
// Dirección de la API de FarmaStock, la misma que usan las apps de escritorio y móvil.
// Se puede cambiar con la variable de entorno FARMASTOCK_API.
return getenv('FARMASTOCK_API') ?: 'http://127.0.0.1:3000/api';
