import { configure } from './config.js';
import { connect } from './db.js';
import { createApp } from './app.js';

const env = configure();
const db = await connect(env);
try {
  await db.query('SELECT id FROM usuarios LIMIT 1');
  const host = env.HOST || '127.0.0.1';
  const port = Number(env.PORT || 3000);
  const server = createApp(db,env).listen(port,host,()=>{
    console.log('FarmaStock ('+db.driver+') en http://'+host+':'+port+'/api/health');
  });
  for (const event of ['SIGINT','SIGTERM']) {
    process.once(event,()=>server.close(async ()=>{await db.close();}));
  }
} catch (err) {
  console.error('No se pudo abrir la base. Revisa .env y ejecuta la preparación del motor correspondiente.',err.code);
  await db.close();
  process.exitCode = 1;
}
