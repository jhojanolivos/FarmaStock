import dotenv from 'dotenv';
import { randomBytes } from 'node:crypto';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';

export function configure(create = false) {
  if (create && !existsSync('.env')) {
    const text = readFileSync('.env.example','utf8')
      .replace(/^(DB_PASSWORD|MYSQL_ROOT_PASSWORD|JWT_SECRET)=$/gm,
        (_, key) => key + '=' + randomBytes(32).toString('hex'));
    writeFileSync('.env', text, {flag:'wx',mode:0o600});
  }
  dotenv.config({quiet:true});
  const env = {...process.env};
  if (process.argv.includes('--sqlite')) env.DB_DRIVER = 'sqlite';
  if (!env.JWT_SECRET || env.JWT_SECRET.length < 32) throw Error('Ejecuta npm run setup para crear .env o corrige JWT_SECRET.');
  return env;
}
