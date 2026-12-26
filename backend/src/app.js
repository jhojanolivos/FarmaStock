import express from 'express';
import cors from 'cors';
import helmet from 'helmet';
import { z } from 'zod';
import { authentication, managers } from './auth.js';
import { register,inventory,alerts,today } from './inventory.js';
import { ApiError,category,supplier,product,state,paramId,requireValue } from './validation.js';

export function createApp(db,env) {
  const app = express();
  const api = express.Router();
  const q = db.query;
  const origins = (env.CORS_ORIGINS || '').split(',').map(x=>x.trim()).filter(Boolean);
  app.use(helmet(),cors({origin:origins}),express.json({limit:'32kb'}));
  app.use((req,res,next)=>{res.set('Cache-Control','no-store');next();});
  app.get('/',(req,res)=>res.json({servicio:'FarmaStock',estado:'/api/health',sesion:'POST /api/auth/login'}));
  app.use('/api',api);
  api.get('/health',async (req,res)=>{
    await q('SELECT id FROM roles WHERE id=1');
    res.json({estado:'ok',motor:db.driver,fecha:today()});
  });
  authentication(api,db,env.JWT_SECRET);

  // Las columnas salen exclusivamente de los esquemas internos validados.
  for (const [table,schema] of Object.entries({categorias:category,proveedores:supplier,medicamentos:product})) {
    api.get('/'+table,async (req,res)=>res.json(await q('SELECT * FROM '+table+' ORDER BY nombre,id')));
    api.post('/'+table,managers,async (req,res)=>{
      const data = schema.parse(req.body);
      const keys = Object.keys(data);
      const result = await q(`INSERT INTO ${table} (${keys.join(',')}) VALUES (${keys.map(()=>'?').join(',')})`,
        Object.values(data));
      res.status(201).json({id:result.insertId,...data});
    });
    api.put('/'+table+'/:id',managers,async (req,res)=>{
      const data = schema.parse(req.body);
      const id = paramId.parse(req.params.id);
      const keys = Object.keys(data);
      const result = await q(`UPDATE ${table} SET ${keys.map(k=>k+'=?').join(',')} WHERE id=?`,
        [...Object.values(data),id]);
      requireValue(result.affectedRows,404,'Registro inexistente');
      res.json({id,...data});
    });
  }
  api.patch('/medicamentos/:id/estado',managers,async (req,res)=>{
    const id = paramId.parse(req.params.id);
    const activo = Number(state.parse(req.body).activo);
    const result = await q('UPDATE medicamentos SET activo=? WHERE id=?',[activo,id]);
    requireValue(result.affectedRows,404,'Medicamento inexistente');
    res.json({id,activo});
  });
  api.get('/inventario',async (req,res)=>res.json(await inventory(db)));
  api.get('/lotes',async (req,res)=>{
    const id = paramId.optional().parse(req.query.medicamento_id);
    res.json(await q('SELECT * FROM lotes'+(id?' WHERE medicamento_id=?':'')+' ORDER BY fecha_vencimiento,id',id?[id]:[]));
  });
  for (const [path,type] of Object.entries({entradas:'ENTRADA',salidas:'SALIDA',bajas:'BAJA'})) {
    api.post('/'+path,...(type==='BAJA'?[managers]:[]),async (req,res)=>{
      const result = await register(db,req.user,type,req.body);
      res.status(result.repetida?200:201).json(result);
    });
  }
  api.get('/movimientos',async (req,res)=>{
    const productId = paramId.optional().parse(req.query.medicamento_id);
    const before = paramId.optional().parse(req.query.antes_de);
    const args = [];
    let sql = `SELECT m.id,m.operacion_id,o.solicitud_id,o.fecha,o.tipo,o.motivo,o.proveedor_id,
      o.usuario_id,u.nombre AS responsable,l.medicamento_id,p.nombre AS medicamento,
      l.numero_lote,l.id AS lote_id,m.cantidad,m.saldo_lote
      FROM movimientos m JOIN operaciones o ON o.id=m.operacion_id JOIN usuarios u ON u.id=o.usuario_id
      JOIN lotes l ON m.lote_id=l.id JOIN medicamentos p ON p.id=l.medicamento_id WHERE 1=1`;
    if (productId) {sql+=' AND l.medicamento_id=?'; args.push(productId);}
    if (before) {sql+=' AND m.id<?'; args.push(before);}
    res.json(await q(sql+' ORDER BY m.id DESC LIMIT 100',args));
  });
  api.get('/alertas',async (req,res)=>{
    const days = z.coerce.number().int().min(0).max(365).default(30).parse(req.query.dias);
    res.json(await alerts(db,days));
  });
  api.get('/dashboard',async (req,res)=>{
    const items = await inventory(db);
    const summary = await alerts(db,30);
    res.json({medicamentos_activos:items.filter(p=>p.activo).length,
      unidades_disponibles:items.reduce((n,p)=>n+p.disponible,0),
      stock_bajo:summary.stock_bajo.length,lotes_vencidos:summary.vencidos.length,
      lotes_proximos:summary.proximos.length});
  });
  app.use((req,res)=>res.status(404).json({error:'Ruta inexistente'}));
  app.use((err,req,res,next)=>{
    if (err instanceof z.ZodError) return res.status(422).json({error:'Datos inválidos',
      campos:err.issues.map(e=>({campo:e.path.join('.'),problema:e.code}))});
    if (err instanceof ApiError) return res.status(err.status).json({error:err.message});
    if (err.type==='entity.parse.failed') return res.status(400).json({error:'JSON inválido'});
    if (err.type==='entity.too.large') return res.status(413).json({error:'Solicitud demasiado grande'});
    if (err.code==='ER_DUP_ENTRY' || err.errcode===2067)
      return res.status(409).json({error:'Registro duplicado'});
    if (err.code==='ER_NO_REFERENCED_ROW_2' || err.errcode===787)
      return res.status(422).json({error:'La referencia indicada no existe'});
    console.error('Error de servicio',err.code || err.name);
    res.status(500).json({error:'Error interno del servicio'});
  });
  return app;
}
