import {connect,initialize} from '../../backend/src/db.js';
import {createApp} from '../../backend/src/app.js';
import bcrypt from '../../backend/node_modules/bcryptjs/index.js';
import {spawn} from 'node:child_process';
import {randomUUID} from 'node:crypto';
import {once} from 'node:events';
import {resolve} from 'node:path';

const db=await connect({DB_DRIVER:'sqlite',SQLITE_FILE:':memory:'});
await initialize(db);
const pass=randomUUID();
for(const rol of [1,3])await db.query('INSERT INTO usuarios (nombre,correo,password_hash,rol_id) VALUES (?,?,?,?)',
  ['Prueba '+rol,'prueba'+rol+'@farmastock.test',await bcrypt.hash(pass,4),rol]);
const http=createApp(db,{JWT_SECRET:randomUUID()}).listen(0,'127.0.0.1');
await once(http,'listening');
try {
 const test=spawn(resolve('build/Pruebas.exe'),[],{stdio:'inherit',windowsHide:true,timeout:90000,
   env:{...process.env,TEST_URL:'http://127.0.0.1:'+http.address().port+'/api',TEST_PASS:pass}});
 const [code]=await once(test,'exit');
 process.exitCode=code??1;
} finally {http.close();await db.close();}
