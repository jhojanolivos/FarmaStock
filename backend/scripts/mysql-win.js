// Instancia privada de desarrollo. Se abre solo en 127.0.0.1 y no registra servicios.
import { configure } from '../src/config.js';
import { existsSync, readFileSync, mkdirSync, writeFileSync, unlinkSync } from 'node:fs';
import { resolve } from 'node:path';
import { execFileSync, spawn } from 'node:child_process';
import { setTimeout as wait } from 'node:timers/promises';
import mysql from 'mysql2/promise';
import { randomBytes } from 'node:crypto';

const env = configure(true);
const base = resolve('../.mysql');
const data = resolve('../mysql-datos');
const bin = resolve(base,'bin/mysqld.exe');
const flag = resolve(data,'bootstrap.local');
const user = env.DB_USER;
const name = env.DB_NAME;
const port = Number(env.DB_PORT);
if (env.DB_DRIVER!=='mysql'||env.DB_HOST!=='127.0.0.1'||!Number.isInteger(port)||port<1024||port>65535||
    ![user,name].every(v=>/^[a-zA-Z0-9_]{1,32}$/.test(v))||
    ![env.DB_PASSWORD,env.MYSQL_ROOT_PASSWORD].every(v=>/^[a-f0-9]{64}$/.test(v))) {
  throw Error('Esta opción necesita el .env local generado automáticamente.');
}
if (!existsSync(bin)) throw Error('Falta el servidor portátil. Ejecuta iniciar-mysql.cmd');
const opts = ['--no-defaults','--basedir='+base,'--datadir='+data,'--innodb-undo-directory='+data,'--innodb-undo-log-truncate=OFF','--innodb-buffer-pool-size=64M'];
if (!existsSync(resolve(data,'mysql'))) {
  mkdirSync(data,{recursive:true});
  console.log('Inicializando MySQL local por primera vez...');
  execFileSync(bin,[...opts,'--initialize','--console'],{windowsHide:true,stdio:'pipe'});
  writeFileSync(flag,[
    "ALTER USER 'root'@'localhost' IDENTIFIED BY '"+env.MYSQL_ROOT_PASSWORD+"';",
    "CREATE DATABASE IF NOT EXISTS "+name+" CHARACTER SET utf8mb4;",
    "CREATE USER IF NOT EXISTS '"+user+"'@'127.0.0.1' IDENTIFIED BY '"+env.DB_PASSWORD+"';",
    "GRANT SELECT, INSERT, UPDATE, CREATE, REFERENCES ON "+name+".* TO '"+user+"'@'127.0.0.1';"
  ].join('\n')+'\n',{mode:0o600});
}
const args = [...opts,'--port='+port,'--bind-address=127.0.0.1','--mysqlx=OFF',
  '--secure-file-priv=NULL','--performance-schema=OFF','--skip-log-bin',
  '--log-error=farmastock.log'];
if (existsSync(flag)) args.push('--init-file='+flag);
const proc = spawn(bin,args,{windowsHide:true,stdio:'inherit'});
const rootOptions = {serverPublicKey:readFileSync(resolve(data,'public_key.pem'),'utf8'),host:'127.0.0.1',port,user:'root',password:env.MYSQL_ROOT_PASSWORD,connectTimeout:1000};
let root;
let closing=false;
async function stop() {
  if (closing) return;
  closing=true;
  if (proc.exitCode===null && proc.signalCode===null && root) {
    try {await root.query('SHUTDOWN');} catch {if (proc.exitCode===null) proc.kill();}
    root.destroy();
  }
}
try {
  for (let i=0;i<120;i++) {
    await wait(500);
    if (proc.exitCode!==null) throw Error('MySQL no pudo arrancar. Revisa mysql-datos/farmastock.log y el puerto '+port);
    try {root=await mysql.createConnection(rootOptions);break;}
    catch(e) {if (i===119 || e.code!=='ECONNREFUSED' && e.code!=='ETIMEDOUT') throw Error('MySQL no respondió: '+e.code);}
  }
  const [[instance]] = await root.query('SELECT @@datadir AS dir');
  if (resolve(instance.dir).toLowerCase()!==data.toLowerCase()) {
    root.destroy(); root=null; throw Error('El puerto está ocupado por otra instancia.');
  }
  root.on('error',()=>{});
  const heartbeat=setInterval(()=>root.ping().catch(()=>{}), 60000);
  heartbeat.unref();
  if (existsSync(flag)) unlinkSync(flag);
  console.log('MySQL local disponible en 127.0.0.1:'+port);
  execFileSync(process.execPath,['scripts/setup.js','--externo'],{stdio:'inherit',windowsHide:true});
  if (process.argv.includes('--test')) {
    const dbName = 'farmastock_test_'+randomBytes(8).toString('hex');
    await root.query('CREATE DATABASE '+dbName+' CHARACTER SET utf8mb4');
    try {
      await root.query("GRANT SELECT, INSERT, UPDATE, CREATE, REFERENCES ON "+dbName+".* TO '"+user+"'@'127.0.0.1'");
      execFileSync(process.execPath,['--test','test/api.test.js'],{stdio:'inherit',windowsHide:true,
        env:{...env,TEST_MYSQL:'1',TEST_DB:dbName}});
    } finally {
      await root.query("REVOKE ALL PRIVILEGES ON "+dbName+".* FROM '"+user+"'@'127.0.0.1'");
      await root.query('DROP DATABASE '+dbName);
    }
  } else {
    const server=spawn(process.execPath,['src/server.js'],{stdio:'inherit',windowsHide:true});
    const onInterrupt=()=>server.kill();
    if (process.stdin.isTTY) {
      console.log('Pulsa Enter para detener la API y MySQL.');
      process.stdin.once('data',()=>{process.stdin.pause(); onInterrupt();});
      server.once('exit',()=>process.stdin.pause());
    }
    process.once('SIGINT',onInterrupt);
    process.once('SIGTERM',onInterrupt);
    proc.once('exit',()=>{if (!closing) server.kill();});
    await new Promise(done=>server.once('exit',code=>{process.exitCode=code??0;done();}));
  }
} finally {await stop(); if (!root && proc.exitCode===null) proc.kill();}
