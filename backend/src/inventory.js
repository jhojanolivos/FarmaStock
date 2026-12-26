import { createHash } from 'node:crypto';
import { movement, requireValue } from './validation.js';

export function today() {
  // Fecha del calendario operativo de la farmacia en Bogotá.
  return new Intl.DateTimeFormat('sv-SE', {timeZone:'America/Bogota'}).format(new Date());
}
function utc() { return new Date().toISOString().slice(0,19).replace('T',' '); }

export async function register(db,user,type,body) {
  const input = movement[type].parse(body);
  const { medicamento_id, solicitud_id, cantidad } = input;
  const digest = createHash('sha256').update(JSON.stringify([user.id,type,input])).digest('hex');
  return db.transaction(async q => {
    // Todos los escritores toman primero el bloqueo del medicamento, incluso al crear lotes.
    const [product] = await q('SELECT activo FROM medicamentos WHERE id=?' + db.lock,[medicamento_id]);
    requireValue(product,404,'Medicamento inexistente');
    const [prev] = await q('SELECT id,huella FROM operaciones WHERE solicitud_id=?',[solicitud_id]);
    if (prev) {
      requireValue(prev.huella === digest,409,'La solicitud ya se usó para otra operación');
      return {operacion_id:prev.id,repetida:true,detalle:await details(q,prev.id)};
    }
    requireValue(product.activo || type === 'BAJA',409,'Medicamento inactivo');
    const day = today();
    const op = await q(`INSERT INTO operaciones
      (solicitud_id,usuario_id,proveedor_id,tipo,fecha,motivo,huella) VALUES (?,?,?,?,?,?,?)`,
      [solicitud_id,user.id,input.proveedor_id ?? null,type,utc(),input.motivo ?? null,digest]);
    async function apply(lot,units) {
      const balance = lot.cantidad + (type === 'ENTRADA' ? units : -units);
      requireValue(balance >= 0 && balance <= 2147483647,409,'Cantidad fuera de rango');
      await q('UPDATE lotes SET cantidad=? WHERE id=?',[balance,lot.id]);
      await q('INSERT INTO movimientos (operacion_id,lote_id,cantidad,saldo_lote) VALUES (?,?,?,?)',
        [op.insertId,lot.id,units,balance]);
    }
    if (type === 'ENTRADA') {
      requireValue(input.fecha_vencimiento >= day,422,'No se admiten entradas de lotes vencidos');
      let [lot] = await q('SELECT * FROM lotes WHERE medicamento_id=? AND numero_lote=?' + db.lock,
        [medicamento_id,input.numero_lote]);
      if (!lot) {
        const result = await q('INSERT INTO lotes (medicamento_id,numero_lote,fecha_vencimiento) VALUES (?,?,?)',
          [medicamento_id,input.numero_lote,input.fecha_vencimiento]);
        lot = {id:result.insertId,cantidad:0};
      } else {
        requireValue(lot.fecha_vencimiento === input.fecha_vencimiento,409,'La fecha difiere de la del lote existente');
      }
      await apply(lot,cantidad);
    } else if (type === 'SALIDA') {
      const lots = await q(`SELECT id,cantidad FROM lotes WHERE medicamento_id=? AND cantidad>0
        AND fecha_vencimiento>=? ORDER BY fecha_vencimiento,id` + db.lock,[medicamento_id,day]);
      let pending = cantidad;
      for (const lot of lots) {
        const units = Math.min(pending,lot.cantidad);
        await apply(lot,units);
        pending -= units;
        if (!pending) break;
      }
      // Si falta stock, la transacción deshace todos los descuentos parciales.
      requireValue(!pending,409,'Existencias vigentes insuficientes');
    } else {
      const [lot] = await q('SELECT id,cantidad FROM lotes WHERE medicamento_id=? AND id=?' + db.lock,
        [medicamento_id,input.lote_id]);
      requireValue(lot,404,'El lote no pertenece al medicamento');
      await apply(lot,cantidad);
    }
    return {operacion_id:op.insertId,repetida:false,detalle:await details(q,op.insertId)};
  });
}

function details(q,op) {
  return q(`SELECT m.lote_id,l.numero_lote,m.cantidad,m.saldo_lote FROM movimientos m
    JOIN lotes l ON l.id=m.lote_id WHERE m.operacion_id=? ORDER BY m.id`,[op]);
}

export function inventory(db,day=today()) {
  return db.query(`SELECT p.id,p.nombre,p.codigo_barras,p.presentacion,p.concentracion,p.stock_minimo,p.activo,
    COALESCE(SUM(l.cantidad),0) AS stock_fisico,
    SUM(CASE WHEN l.fecha_vencimiento>=? AND p.activo=1 THEN l.cantidad ELSE 0 END) AS disponible,
    SUM(CASE WHEN l.fecha_vencimiento<? THEN l.cantidad ELSE 0 END) AS vencido
    FROM medicamentos p LEFT JOIN lotes l ON p.id=l.medicamento_id
    GROUP BY p.id,p.nombre,p.codigo_barras,p.presentacion,p.concentracion,p.stock_minimo,p.activo
    ORDER BY p.nombre,p.id`,[day,day]);
}

export async function alerts(db,days) {
  const day = today();
  const until = new Date(Date.parse(day) + days * 86400000).toISOString().slice(0,10);
  const products = await inventory(db,day);
  const lots = await db.query(`SELECT l.*,p.nombre FROM lotes l JOIN medicamentos p ON p.id=l.medicamento_id
    WHERE l.cantidad>0 AND l.fecha_vencimiento<=? ORDER BY l.fecha_vencimiento,l.id`,[until]);
  return {
    fecha:day,hasta:until,
    stock_bajo:products.filter(p=>p.activo && p.disponible<=p.stock_minimo),
    vencidos:lots.filter(l=>l.fecha_vencimiento<day),
    proximos:lots.filter(l=>l.fecha_vencimiento>=day)
  };
}
