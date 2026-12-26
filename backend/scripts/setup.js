import { configure } from '../src/config.js';
import { connect, initialize } from '../src/db.js';
import { randomBytes } from 'node:crypto';
import { writeFileSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import bcrypt from 'bcryptjs';

const env = configure(true);
if (env.DB_DRIVER === 'mysql' && !process.argv.includes('--externo')) {
  execFileSync('docker', ['compose','up','-d','--wait','db'], {stdio:'inherit'});
}
const db = await connect(env);
try {
  await initialize(db);
  const [row] = await db.query('SELECT COUNT(*) AS total FROM usuarios');
  if (!row.total) {
    const correo = env.ADMIN_EMAIL.trim().toLowerCase();
    const password = randomBytes(18).toString('base64url');
    const file = 'acceso-' + db.driver + '.local';
    const hash = await bcrypt.hash(password, 12);
    await db.transaction(async q => {
      await q('INSERT INTO usuarios (nombre,correo,password_hash,rol_id) VALUES (?,?,?,1)',
        ['Administrador',correo,hash]);
      writeFileSync(file, 'Correo: ' + correo + '\nClave inicial: ' + password +
        '\nCambia la clave y elimina este archivo después del primer acceso.\n', {mode:0o600});
    });
    console.log('Credenciales iniciales en backend/' + file);
  }
  console.log('Base lista (' + db.driver + '). Se conservaron los registros existentes.');
} finally { await db.close(); }
