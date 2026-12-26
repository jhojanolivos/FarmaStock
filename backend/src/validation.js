import { z } from 'zod';

export class ApiError extends Error {
  constructor(status, message) { super(message); this.status = status; }
}
export function requireValue(value, status, message) {
  if (!value) throw new ApiError(status,message);
  return value;
}
export const text = max => z.string().trim().min(1).max(max);
const code = max => text(max).regex(/^[a-zA-Z0-9._/-]+$/).toUpperCase();
export const id = z.number().int().min(1).max(2147483647);
export const paramId = z.coerce.number().int().min(1).max(2147483647);
const email = text(160).toLowerCase().email();
const password = z.string().min(12).refine(v => Buffer.byteLength(v) <= 72, 'Máximo 72 bytes');
export const login = z.strictObject({correo:email,password:z.string().min(1).max(72).refine(v=>Buffer.byteLength(v)<=72)});
export const newUser = z.strictObject({nombre:text(100),correo:email,password,rol_id:id.max(3)});
export const changePassword = z.strictObject({actual:login.shape.password,nueva:password});
export const category = z.strictObject({nombre:text(80)});
export const supplier = z.strictObject({nombre:text(120),nit:code(25),telefono:text(30).nullable().default(null)});
export const product = z.strictObject({
  codigo_barras:code(40),nombre:text(120),principio_activo:text(120),
  concentracion:text(60),presentacion:text(80),categoria_id:id,
  stock_minimo:z.number().int().min(0).max(100000000)
});
export const state = z.strictObject({activo:z.boolean()});
const common = {medicamento_id:id,cantidad:id.max(1000000),solicitud_id:z.uuid().toLowerCase()};
export const movement = {
  ENTRADA:z.strictObject({...common,proveedor_id:id,numero_lote:code(60),
    fecha_vencimiento:z.iso.date().refine(v=>v >= '1000-01-01')}),
  SALIDA:z.strictObject({...common,motivo:text(200).optional()}),
  BAJA:z.strictObject({...common,lote_id:id,motivo:text(200)})
};
