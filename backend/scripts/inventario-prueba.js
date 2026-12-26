/**
 * Inventario de práctica de FarmaStock. Desde backend, con el servidor activo:
 * node scripts/inventario-prueba.js
 * No borra ni reinicia productos. La segunda ejecución conserva los cambios.
 */
import { randomUUID, createHash } from 'node:crypto';
import assert from 'node:assert/strict';
import { configure } from '../src/config.js';
import { connect, initialize } from '../src/db.js';
import { register, today, inventory, alerts } from '../src/inventory.js';
import { product, supplier } from '../src/validation.js';

const training = process.argv.includes('--ensayo');
const env = training ? {DB_DRIVER:'sqlite',SQLITE_FILE:':memory:'} : configure();
if (!training && (env.DB_DRIVER !== 'mysql' || env.DB_HOST !== '127.0.0.1' || env.DB_NAME !== 'farmastock'))
  throw Error('La carga solo se permite en la base MySQL local farmastock.');
const db = await connect(env);
const date = today();
const offset = days => new Date(Date.parse(date)+days*86400000).toISOString().slice(0,10);

const prefix = 'PRB-';
const label = 'PRB · Inventario académico';
const vendors = ['Distribuidora Arrayán','Suministros del Río','Depósito Los Cedros','Comercializadora Altiplano'];
const categories = ['Analgésicos','Antibióticos','Antihistamínicos','Otros','Digestivos','Dermatológicos','Cardiovasculares','Vitaminas y minerales','Respiratorios'];
// Nombre, concentración, presentación, categoría, mínimo, pares [cantidad, días hasta vencer],
// salida, baja en el último lote y estado. Las cantidades son unidades de la presentación.
const rows = [
 ['Acetaminofén','500 mg','Caja x 10 tabletas',0,10,[[5,15],[20,240]]],
 ['Ibuprofeno','400 mg','Caja x 10 tabletas',0,6,[[8,-12],[12,180]]],
 ['Loratadina','10 mg','Caja x 10 tabletas',2,10,[[15,120]],12],
 ['Omeprazol','20 mg','Caja x 14 cápsulas',4,8,[[18,150]],18],
 ['Cetirizina','10 mg','Caja x 10 tabletas',2,5,[[6,22],[22,270]],9],
 ['Naproxeno','250 mg','Caja x 10 tabletas',0,12,[[18,18],[32,280]],4],
 ['Amoxicilina','500 mg','Caja x 12 cápsulas',1,10,[[30,140],[20,330]],9],
 ['Azitromicina','500 mg','Caja x 3 tabletas',1,5,[[12,160]],7],
 ['Diclofenaco','1 %','Tubo x 50 g',5,6,[[20,27]],2,1],
 ['Clotrimazol','1 %','Tubo x 20 g',5,8,[[16,90],[14,300]],6],
 ['Hidrocortisona','1 %','Tubo x 15 g',5,4,[[4,-5]]],
 ['Losartán','50 mg','Caja x 30 tabletas',6,12,[[25,135],[42,310]],11],
 ['Amlodipino','5 mg','Caja x 30 tabletas',6,8,[[24,210]],3],
 ['Enalapril','10 mg','Caja x 30 tabletas',6,8,[[17,75]],13],
 ['Metformina','850 mg','Caja x 30 tabletas',3,15,[[35,110],[34,270]],7],
 ['Ácido ascórbico','500 mg','Frasco x 30 tabletas',7,10,[[22,12],[20,300]],10],
 ['Ácido fólico','1 mg','Caja x 30 tabletas',7,8,[[28,365]],4],
 ['Sulfato ferroso','200 mg','Caja x 30 tabletas',7,5,[[10,90]],2,1],
 ['Salbutamol','100 mcg/dosis','Inhalador x 200 dosis',8,7,[[14,200]],5],
 ['Ambroxol','15 mg/5 mL','Frasco x 120 mL',8,6,[[13,24],[7,145]],2],
 ['Simeticona','80 mg','Caja x 10 tabletas',4,5,[[18,280]],5],
 ['Cloruro de sodio','0,9 %','Frasco x 100 mL',3,15,[[35,210],[20,365]],4,1],
 ['Acetaminofén','150 mg/5 mL','Frasco x 60 mL',0,5,[[18,155]],6],
 ['Loratadina','5 mg/5 mL','Frasco x 100 mL',2,3,[[6,140]],6,0,0]
];
const code = i => prefix+String(i+1).padStart(3,'0');
const codes = new Set(rows.map((_,i)=>code(i)));
async function seed(q){
  // Serializa la carga y utiliza la cuenta administradora existente sin alterar sus permisos.
  const [admin]=await q('SELECT id FROM usuarios WHERE rol_id=1 AND activo=1 ORDER BY id LIMIT 1'+db.lock);
  if(!admin) throw Error('Falta administrador activo.');
  const existing=await q("SELECT codigo_barras FROM medicamentos WHERE codigo_barras LIKE 'PRB-%'");
  if(existing.length){
    if(rows.every((_,i)=>existing.some(p=>p.codigo_barras===code(i))))return 'Ya existe la carga. No se modificó ningún registro.';
    throw Error('Hay códigos PRB- en uso. Se canceló para proteger los datos.');
  }
  const cats=[];
  for(const name of categories){
    const [row]=await q('SELECT id FROM categorias WHERE nombre=?',[name]);
    cats.push(row?.id ?? (await q('INSERT INTO categorias (nombre) VALUES (?)',[name])).insertId);
  }
  const suppliers=[];
  for(const [i,name] of vendors.entries()){
    const v=supplier.parse({nombre:'[PRB] '+name,nit:'PRB-P0'+(i+1)});
    suppliers.push((await q('INSERT INTO proveedores (nombre,nit) VALUES (?,?)',[v.nombre,v.nit])).insertId);
  }
  // Los servicios normales usan la misma transacción que los catálogos.
  const tx={lock:db.lock,transaction:fn=>fn(q)};
  for(const [i,[name,strength,pack,category,min,lots,out=0,loss=0,active=1]] of rows.entries()){
    const p=product.parse({nombre:name,codigo_barras:code(i),principio_activo:name,concentracion:strength,
      presentacion:pack,categoria_id:cats[category],stock_minimo:min});
    const fields=Object.keys(p);
    const med=(await q('INSERT INTO medicamentos ('+fields.join(',')+') VALUES ('+fields.map(()=>'?').join(',')+')',Object.values(p))).insertId;
    let last;
    const request=qty=>({medicamento_id:med,cantidad:qty,solicitud_id:randomUUID()});
    for(const [j,[qty,days]] of lots.entries()){
      const lot=code(i)+'-'+String.fromCharCode(65+j);
      const vendor=suppliers[(i+j)%suppliers.length];
      if(days<0){
        // Importación histórica. La mercancía se recibió cuando el lote todavía estaba vigente.
        const received=offset(days-60)+' 15:00:00';
        const uuid=randomUUID();
        last=(await q('INSERT INTO lotes (medicamento_id,numero_lote,fecha_vencimiento,cantidad) VALUES (?,?,?,?)',
          [med,lot,offset(days),qty])).insertId;
        const op=await q('INSERT INTO operaciones (solicitud_id,usuario_id,proveedor_id,tipo,fecha,motivo,huella) VALUES (?,?,?,?,?,?,?)',
          [uuid,admin.id,vendor,'ENTRADA',received,label+' · Recepción histórica',createHash('sha256').update(uuid).digest('hex')]);
        await q('INSERT INTO movimientos (operacion_id,lote_id,cantidad,saldo_lote) VALUES (?,?,?,?)',[op.insertId,last,qty,qty]);
      }else{
        const op=await register(tx,admin,'ENTRADA',{...request(qty),proveedor_id:vendor,numero_lote:lot,fecha_vencimiento:offset(days)});
        last=op.detalle[0].lote_id;
        await q('UPDATE operaciones SET motivo=? WHERE id=?',[label+' · Recepción',op.operacion_id]);
      }
    }
    if(out)await register(tx,admin,'SALIDA',{...request(out),motivo:label+' · Salida de prueba'});
    if(loss)await register(tx,admin,'BAJA',{...request(loss),lote_id:last,motivo:label+' · Empaque deteriorado'});
    if(!active)await q('UPDATE medicamentos SET activo=0 WHERE id=?',[med]);
  }
  const seeded=(await inventory({query:q},date)).filter(p=>codes.has(p.codigo_barras));
  assert.equal(seeded.length,rows.length);
  for(const p of seeded){
    const [,,,,,lots,out=0,loss=0,active=1]=rows[Number(p.codigo_barras.slice(4))-1];
    const physical=lots.reduce((s,[n])=>s+n,0)-out-loss;
    const expired=lots.reduce((s,[n,d])=>s+(d<0?n:0),0);
    assert.equal(p.stock_fisico,physical);
    assert.equal(p.disponible,active?(physical-expired):0);
    assert.equal(p.vencido,expired);
  }
  const moves=await q("SELECT m.lote_id,m.cantidad,m.saldo_lote,o.tipo,l.cantidad AS final FROM movimientos m JOIN operaciones o ON o.id=m.operacion_id JOIN lotes l ON l.id=m.lote_id WHERE l.numero_lote LIKE 'PRB-%' ORDER BY m.id");
  const balances=new Map();
  for(const m of moves){
    const saldo=(balances.get(m.lote_id)?.saldo??0)+(m.tipo==='ENTRADA'?m.cantidad:-m.cantidad);
    assert.equal(m.saldo_lote,saldo);
    balances.set(m.lote_id,{saldo,final:m.final});
  }
  assert.equal(balances.size,rows.reduce((s,r)=>s+r[5].length,0));
  for(const b of balances.values())assert.equal(b.saldo,b.final);
  return 'Carga verificada antes de confirmar.';
}
try{
  if(training){
    await initialize(db);
    await db.query("INSERT INTO usuarios (nombre,correo,password_hash,rol_id) VALUES ('Ensayo','ensayo@farmastock.test','sin-acceso',1)");
  }
  console.log(await db.transaction(seed));
  if(training)console.log(await db.transaction(seed));
  const all=await inventory(db),a=await alerts(db,30);
  const stock=all.filter(p=>codes.has(p.codigo_barras));
  const ids=new Set(stock.map(p=>p.id));
  console.log({productos:stock.length,activos:stock.filter(p=>p.activo).length,
    fisico:stock.reduce((s,p)=>s+p.stock_fisico,0),disponible:stock.reduce((s,p)=>s+p.disponible,0),
    vencido:stock.reduce((s,p)=>s+p.vencido,0),stock_bajo:a.stock_bajo.filter(p=>ids.has(p.id)).length,
    lotes_proximos:a.proximos.filter(l=>ids.has(l.medicamento_id)).length,lotes_vencidos:a.vencidos.filter(l=>ids.has(l.medicamento_id)).length});
}finally{await db.close();}

