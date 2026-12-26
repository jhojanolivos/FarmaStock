import bcrypt from 'bcryptjs';
import jwt from 'jsonwebtoken';
import { rateLimit } from 'express-rate-limit';
import { login,newUser,changePassword,state,paramId,requireValue } from './validation.js';

export const managers = (req,res,next) => {
  requireValue([1,2].includes(req.user.rol_id),403,'Acceso restringido');
  next();
};
const admin = (req,res,next) => {
  requireValue(req.user.rol_id===1,403,'Solo administración');
  next();
};

const fields = 'SELECT u.id,u.nombre,u.correo,u.rol_id,r.nombre AS rol,u.activo FROM usuarios u JOIN roles r ON u.rol_id=r.id';
export function authentication(api,db,secret) {
  const q = db.query;
  const audience = 'farmastock-' + db.driver;
  const dummy = bcrypt.hashSync('relleno',12);
  api.post('/auth/login',rateLimit({windowMs:60000,limit:20,skipSuccessfulRequests:true,
    message:{error:'Demasiados intentos. Intenta más tarde.'}}),async (req,res) => {
    const data = login.parse(req.body);
    const [account] = await q('SELECT * FROM usuarios WHERE correo=?',[data.correo]);
    const matches = await bcrypt.compare(data.password,account?.password_hash || dummy);
    requireValue(matches && account?.activo,401,'Credenciales inválidas');
    const token = jwt.sign({v:account.version_token},secret,{
      subject:String(account.id),algorithm:'HS256',audience,expiresIn:'2h'
    });
    const [usuario] = await q(fields+' WHERE u.id=?',[account.id]);
    res.json({token,usuario});
  });
  api.use(async (req,res,next) => {
    let claims;
    try {
      const token = req.get('Authorization')?.match(/^Bearer (\S+)$/i)?.[1];
      claims = jwt.verify(token,secret,{algorithms:['HS256'],audience});
    } catch { return res.status(401).json({error:'Inicia sesión de nuevo'}); }
    const [user] = await q(fields+' WHERE u.id=? AND u.version_token=? AND u.activo=1',[claims.sub,claims.v]);
    req.user = requireValue(user,401,'Sesión inválida');
    next();
  });
  api.get('/auth/me',(req,res)=>res.json(req.user));
  api.put('/auth/password',async (req,res)=>{
    const {actual,nueva} = changePassword.parse(req.body);
    const [account] = await q('SELECT password_hash FROM usuarios WHERE id=?',[req.user.id]);
    requireValue(await bcrypt.compare(actual,account.password_hash),403,'Clave actual incorrecta');
    requireValue(actual!==nueva,422,'Usa una clave diferente');
    const result = await q('UPDATE usuarios SET password_hash=?,version_token=version_token+1 WHERE id=? AND password_hash=?',
      [await bcrypt.hash(nueva,12),req.user.id,account.password_hash]);
    requireValue(result.affectedRows,409,'Vuelve a iniciar sesión');
    res.status(204).end();
  });
  api.get('/usuarios',admin,async (req,res)=>res.json(await q(fields+' ORDER BY u.id')));
  api.get('/roles',admin,async (req,res)=>res.json(await q('SELECT * FROM roles ORDER BY id')));
  api.post('/usuarios',admin,async (req,res)=>{
    const u = newUser.parse(req.body);
    const result = await q('INSERT INTO usuarios (nombre,correo,password_hash,rol_id) VALUES (?,?,?,?)',
      [u.nombre,u.correo,await bcrypt.hash(u.password,12),u.rol_id]);
    res.status(201).json({id:result.insertId});
  });
  api.patch('/usuarios/:id/estado',admin,async (req,res)=>{
    const id = paramId.parse(req.params.id);
    requireValue(id!==req.user.id,409,'No puedes cambiar tu propio estado');
    const result = await q('UPDATE usuarios SET activo=?,version_token=version_token+1 WHERE id=?',
      [Number(state.parse(req.body).activo),id]);
    requireValue(result.affectedRows,404,'Usuario inexistente');
    res.status(204).end();
  });
}
