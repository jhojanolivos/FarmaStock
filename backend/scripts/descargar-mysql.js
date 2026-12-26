import { execFileSync } from 'node:child_process';
import { readFileSync,unlinkSync,renameSync,existsSync } from 'node:fs';
import { createHash } from 'node:crypto';
const version = 'mysql-8.4.13.1-winx64';
const zip = '../'+version+'.zip';
if (existsSync('../.mysql')) throw Error('La carpeta .mysql ya existe. Revisa la instalación.');
console.log('Descargando MySQL Community para Windows x64 (268 MiB)...');
execFileSync('curl.exe',['-fSL','--proto','=https','--proto-redir','=https',
  'https://dev.mysql.com/get/Downloads/MySQL-8.4/'+version+'.zip','-o',zip],{stdio:'inherit'});
const hash = createHash('sha256').update(readFileSync(zip)).digest('hex');
if (hash!=='b96b13299bd0e74deaf543ae77d7aea5dac57bfae24ae30902d8899912a43382')
  throw Error('El archivo descargado difiere de la distribución verificada.');
execFileSync('tar.exe',['-xf',zip,'-C','..']);
renameSync('../'+version,'../.mysql');
unlinkSync(zip);
