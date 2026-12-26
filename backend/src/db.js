import mysql from 'mysql2/promise';
import { readFileSync,existsSync } from 'node:fs';

export async function connect(env) {
  if (env.DB_DRIVER === 'sqlite') {
    const { DatabaseSync } = await import('node:sqlite');
    const db = new DatabaseSync(env.SQLITE_FILE || './farmastock.sqlite');
    db.exec('PRAGMA foreign_keys=ON; PRAGMA busy_timeout=5000;');
    const q = async (sql, args = []) => {
      const stmt = db.prepare(sql);
      if (/^\s*SELECT/i.test(sql)) return stmt.all(...args);
      const result = stmt.run(...args);
      return { insertId: Number(result.lastInsertRowid), affectedRows: result.changes };
    };
    // SQLite comparte una conexión. Encolar también las lecturas evita exponer cambios parciales.
    let queue = Promise.resolve();
    function schedule(fn) {
      const job = queue.then(fn);
      queue = job.catch(() => {});
      return job;
    }
    return {
      driver: 'sqlite', lock: '',
      query: (...params) => schedule(() => q(...params)),
      transaction: fn => schedule(async () => {
        db.exec('BEGIN IMMEDIATE');
        try {
          const value = await fn(q);
          db.exec('COMMIT');
          return value;
        } catch (e) { db.exec('ROLLBACK'); throw e; }
      }),
      close: () => schedule(() => db.close())
    };
  }
  if (env.DB_DRIVER !== 'mysql') throw Error('Define DB_DRIVER en .env. Ejecuta npm run setup.');
  const pinned = env.DB_PUBLIC_KEY || (env.DB_HOST==='127.0.0.1' && existsSync('../mysql-datos/public_key.pem') ? '../mysql-datos/public_key.pem' : null);
  const pool = mysql.createPool({
    serverPublicKey:pinned ? readFileSync(pinned,'utf8') : undefined,
    allowPublicKeyRetrieval:!pinned && env.DB_HOST==='127.0.0.1',
    host: env.DB_HOST, port: Number(env.DB_PORT), user: env.DB_USER,
    password: env.DB_PASSWORD, database: env.DB_NAME, charset: 'utf8mb4',
    connectionLimit: 8, dateStrings: true, decimalNumbers: true, connectTimeout: 5000
  });
  const query = client => async (sql, args = []) => (await client.execute(sql, args))[0];
  return {
    driver: 'mysql', lock: ' FOR UPDATE', query: query(pool),
    async transaction(fn) {
      const conn = await pool.getConnection();
      try {
        await conn.beginTransaction();
        const value = await fn(query(conn));
        await conn.commit();
        return value;
      } catch (e) { await conn.rollback(); throw e; }
      finally { conn.release(); }
    },
    close: () => pool.end()
  };
}

export async function initialize(db) {
  for (const file of ['schema.sql','catalogos.sql']) {
    let sql = readFileSync(new URL('../../database/' + file, import.meta.url), 'utf8')
      .replace(/^--.*$/gm, '');
    if (db.driver === 'sqlite') {
      sql = sql.replaceAll('INT AUTO_INCREMENT PRIMARY KEY','INTEGER PRIMARY KEY AUTOINCREMENT')
        .replaceAll(' ENGINE=InnoDB','').replaceAll('INSERT IGNORE','INSERT OR IGNORE');
    }
    for (const statement of sql.split(';').map(s => s.trim()).filter(Boolean)) {
      await db.query(statement);
    }
  }
}

