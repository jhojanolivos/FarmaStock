import test from 'node:test';
import assert from 'node:assert/strict';
import { once } from 'node:events';
import { randomUUID } from 'node:crypto';
import bcrypt from 'bcryptjs';
import { connect,initialize } from '../src/db.js';
import { createApp } from '../src/app.js';
import { today } from '../src/inventory.js';

test('FarmaStock · API HTTP y persistencia',async t=>{
  // Por defecto toda la prueba vive en memoria. Para MySQL se exige una BD de prueba vacía.
  const useMysql = process.env.TEST_MYSQL === '1';
  if (useMysql) assert.match(process.env.TEST_DB,/^farmastock_test_[a-f0-9]{16}$/);
  const db = await connect(useMysql ? {...process.env,DB_DRIVER:'mysql',DB_NAME:process.env.TEST_DB}
    : {DB_DRIVER:'sqlite',SQLITE_FILE:':memory:'});
  t.after(()=>db.close());
  if (useMysql) assert.equal((await db.query('SHOW TABLES')).length,0);
  await initialize(db);
  await initialize(db);
  const account = {correo:'prueba@farmastock.test',password:randomUUID()};
  await db.query('INSERT INTO usuarios (nombre,correo,password_hash,rol_id) VALUES (?,?,?,1)',
    ['Admin',account.correo,await bcrypt.hash(account.password,4)]);
  const app = createApp(db,{JWT_SECRET:randomUUID()});
  const server = app.listen(0,'127.0.0.1');
  await once(server,'listening');
  t.after(()=>new Promise(resolve=>server.close(resolve)));
  const url = 'http://127.0.0.1:'+server.address().port+'/api/';
  let token;
  async function call(path,data,auth=token,method=data?'POST':'GET') {
    const r = await fetch(url+path,{method,headers:{'Content-Type':'application/json',
      ...(auth?{Authorization:'Bearer '+auth}:{})},body:data?JSON.stringify(data):undefined});
    return {status:r.status,data:r.status===204?null:await r.json()};
  }
  async function check(path,data,status=200,auth=token,method) {
    const r = await call(path,data,auth,method);
    assert.equal(r.status,status,path+': '+JSON.stringify(r.data));
    return r.data;
  }
  const date = delta=>new Date(Date.parse(today())+delta*86400000).toISOString().slice(0,10);
  let med,provider,aux,lot;
  const prod={nombre:'Producto de prueba',codigo_barras:'ABC01',principio_activo:'Ejemplo',
    concentracion:'20 mg',presentacion:'Caja',categoria_id:4,stock_minimo:4};
  const entry=(numero_lote,cantidad,days)=>({medicamento_id:med,proveedor_id:provider,numero_lote,
    cantidad,fecha_vencimiento:date(days),solicitud_id:randomUUID()});
  const out=cantidad=>({medicamento_id:med,cantidad,solicitud_id:randomUUID()});
  const stock=async ()=>(await check('inventario'))[0];
  await t.test('Salud, acceso restringido y usuario sin hash',async()=>{
    assert.equal((await check('health')).estado,'ok');
    await check('inventario',null,401);
    await check('auth/login',{...account,password:'incorrecta'},401);
    token=(await check('auth/login',account)).token;
    assert.ok(token);
    assert.equal((await check('auth/me')).password_hash,undefined);
    assert.equal((await check('roles')).length,3);
  });
  await t.test('Catálogos, duplicados y referencias inexistentes',async()=>{
    provider=(await check('proveedores',{nombre:'Demo',nit:'90001'},201)).id;
    await check('medicamentos',{...prod,categoria_id:88},422);
    med=(await check('medicamentos',prod,201)).id;
    await check('medicamentos',prod,409);
    await check('medicamentos/'+med,{...prod,nombre:'Prueba'},200,token,'PUT');
  });
  await t.test('Permisos del auxiliar',async()=>{
    const credentials={...account,correo:'aux@farmastock.test'};
    await check('usuarios',{...credentials,nombre:'Auxiliar',rol_id:3},201);
    aux=(await check('auth/login',credentials)).token;
    await check('medicamentos',prod,403,aux);
    await check('usuarios',null,403,aux);
    await check('bajas',{},403,aux);
  });
  await t.test('Validación de cantidades, fechas y proveedor',async()=>{
    await check('entradas',entry('AA',0,1),422);
    await check('entradas',entry('AA',1,-1),422);
    await check('entradas',{...entry('AA',2,1),proveedor_id:99},422);
    await check('salidas',out(-1),422);
    assert.equal((await stock()).stock_fisico,0);
  });
  await t.test('Entrada, reintento y conflicto de solicitud o vencimiento',async()=>{
    const input=entry('TARDIO',10,60);
    await check('entradas',input,201,aux);
    assert.equal((await check('entradas',input,200,aux)).repetida,true);
    await check('entradas',{...input,cantidad:1},409,aux);
    await check('entradas',entry('TARDIO',2,61),409);
    await check('entradas',entry('PRONTO',5,5),201);
    assert.equal((await stock()).disponible,15);
    assert.equal((await check('alertas')).proximos.length,1);
  });
  await t.test('FEFO consume primero el lote que vence antes y reparte la salida',async()=>{
    const r=await check('salidas',out(7),201);
    assert.deepEqual(r.detalle.map(x=>[x.numero_lote,x.cantidad]),[['PRONTO',5],['TARDIO',2]]);
    assert.equal((await stock()).disponible,8);
    lot=r.detalle[1].lote_id;
  });
  await t.test('Reversión completa ante stock insuficiente',async()=>{
    await check('salidas',out(9),409);
    assert.equal((await stock()).disponible,8);
    assert.equal((await check('movimientos')).length,4);
  });
  await t.test('Dos salidas simultáneas de 6 sobre 8, solo una se confirma',async()=>{
    const results=await Promise.all([call('salidas',out(6)),call('salidas',out(6),aux)]);
    assert.deepEqual(results.map(r=>r.status).sort(),[201,409]);
    assert.equal((await stock()).disponible,2);
    assert.equal((await check('dashboard')).stock_bajo,1);
  });
  await t.test('Vencimiento simulado, bloqueo de salida y baja auditada',async()=>{
    await db.query('UPDATE lotes SET fecha_vencimiento=? WHERE id=?',[date(-1),lot]);
    assert.equal((await stock()).vencido,2);
    assert.equal((await check('alertas')).vencidos.length,1);
    await check('salidas',out(1),409);
    await check('bajas',{...out(2),lote_id:lot,motivo:'Vencimiento'},201);
    assert.equal((await stock()).stock_fisico,0);
    assert.equal((await check('movimientos'))[0].tipo,'BAJA');
  });
  await t.test('Desactivar producto y revocar sesiones tras cambiar clave',async()=>{
    await check('medicamentos/'+med+'/estado',{activo:false},200,token,'PATCH');
    await check('entradas',entry('AA',1,1),409);
    const nueva=randomUUID();
    await check('auth/password',{actual:account.password,nueva},204,token,'PUT');
    await check('auth/me',null,401);
    await check('auth/login',{...account,password:nueva});
  });
});

