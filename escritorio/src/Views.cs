using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace FarmaStock {
  internal partial class Desk {
    internal bool CanExport {get{return api.Manager;}}
    internal void Report(string msg){Message(msg);}
    internal Task Reload(){return Refresh();}
    async Task<Ledger> Load(string page,int id){
      switch(page){
        case "Inventario":return await Inventory();
        case "Lotes":return await Lots(id);
        case "Movimientos":return await History(id);
        case "Alertas":return await Alerts();
        case "Usuarios":return await Users();
        default:return await Catalogue(page);
      }
    }
    static bool Active(Row row){return row.Number("activo")==1;}
    async Task<Ledger> Inventory(){
      var stock=api.Rows("inventario");
      var products=api.Rows("medicamentos");
      await Task.WhenAll(stock,products);
      var details=products.Result.ToDictionary(p=>p.Id);
      foreach(var p in stock.Result){
        p["estado"]=Rules.StockState(p);
        if(details.ContainsKey(p.Id)){
          p["principio_activo"]=details[p.Id]["principio_activo"];
          p["categoria_id"]=details[p.Id]["categoria_id"];
        }
      }
      var sheet=new Ledger(this,"Inventario",stock.Result,api.Manager?
        "Aún no hay medicamentos. Registra el primero con «Nuevo medicamento».":"Aún no hay medicamentos registrados.",
        "Buscar por nombre, principio activo o código de barras");
      sheet.Filter(new[]{"Todos los estados","En stock","Stock bajo","Agotado","Con vencidos","Inactivo"},
        (r,f)=>f=="Con vencidos"?r.Number("vencido")>0:r.Text("estado")==f);
      sheet.Columns("codigo_barras|Código|114|code","nombre|Medicamento|200|bold","concentracion|Concentración|121",
        "presentacion|Presentación|112","disponible|Disponible|99|n","stock_minimo|Mínimo|76|n","vencido|Vencido|81|n","estado|Estado|100");
      if(api.Manager)sheet.Create("Nuevo medicamento",()=>Product(null));
      sheet.Tool("Entrada",r=>Move("Entrada",r),Active,true);
      sheet.Tool("Salida",r=>Move("Salida",r),r=>r.Number("disponible")>0);
      sheet.Tool("Ver lotes",r=>ShowSheet("Lotes",r.Id));
      sheet.Tool("Historial",r=>ShowSheet("Movimientos",r.Id));
      if(api.Manager)sheet.Tool("Editar",Product);
      sheet.Open(r=>ShowSheet("Lotes",r.Id));
      return sheet;
    }
    async Task<Row> FindProduct(int id){
      var p=(await api.Rows("inventario")).FirstOrDefault(r=>r.Id==id);
      if(p==null)throw new Problem("El medicamento ya no está en el inventario.");
      return p;
    }
    async Task<Ledger> Lots(int id){
      var p=await FindProduct(id);
      var rows=await api.Rows("lotes?medicamento_id="+id);
      string day=(await api.Send("health")).Text("fecha");
      foreach(var r in rows){
        r["vence"]=Rules.Day(r.Text("fecha_vencimiento"));
        r["estado"]=r.Number("cantidad")==0?"Agotado":String.CompareOrdinal(r.Text("fecha_vencimiento"),day)<0?"Vencido":Active(p)?"Vigente":"Inactivo";
        r["producto"]=p.Text("nombre")+" "+p.Text("concentracion");
      }
      var s=new Ledger(this,"Lotes",rows,"No hay entradas para este medicamento.","Buscar lote");
      s.Columns("producto|Medicamento|200|bold","numero_lote|Lote|140|code","vence|Vencimiento|125","cantidad|Existencias|102|n","estado|Estado|100");
      s.Filter(new[]{"Todos los lotes","Vigente","Vencido","Agotado","Inactivo"},(r,f)=>r.Text("estado")==f);
      s.Tool("Inventario",r=>ShowSheet("Inventario"),null,false,true,false);
      if(Active(p))s.Tool("Entrada",r=>Move("Entrada",p),null,true,false,false);
      if(p.Number("disponible")>0)s.Tool("Salida FEFO",r=>Move("Salida",p),null,false,false,false);
      if(api.Manager)s.Tool("Dar de baja",r=>Move("Baja",p,r),r=>r.Number("cantidad")>0);
      s.Tool("Historial",r=>ShowSheet("Movimientos",id),null,false,false,false);
      s.TitleDetail(p.Text("nombre")+"   ·   "+p.Text("concentracion")+"   ·   "+p.Text("presentacion")+"   ·   "+p.Text("codigo_barras"));
      return s;
    }
    async Task<Ledger> History(int id){
      string path="movimientos?"+(id==0?"":"medicamento_id="+id+"&");
      var rows=await api.Rows(path);
      var suppliers=(await api.Rows("proveedores")).ToDictionary(p=>p.Id,p=>p.Text("nombre"));
      Action<List<Row>> format=list=>{
        foreach(var r in list){
          r["fecha_local"]=Rules.LocalTime(r.Text("fecha"));
          int key=(int)r.Number("proveedor_id");
          r["proveedor"]=suppliers.ContainsKey(key)?suppliers[key]:"";
        }
      };
      format(rows);
      var s=new Ledger(this,"Movimientos",rows,"Todavía no hay movimientos.","Buscar en movimientos cargados por medicamento, lote u operador");
      if(id!=0){
        var p=await FindProduct(id);
        s.TitleDetail(p.Text("nombre")+"   ·   "+p.Text("concentracion")+"   ·   "+p.Text("codigo_barras"));
        s.Tool("Ver todos",r=>ShowSheet("Movimientos"),null,false,true,false);
      }
      s.Filter(new[]{"Todos los tipos","Entrada","Salida","Baja"},(r,f)=>r.Text("tipo")==f.ToUpperInvariant());
      s.Columns("fecha_local|Fecha Bogotá|152","tipo|Tipo|89","medicamento|Medicamento|200|bold","numero_lote|Lote|108|code",
        "cantidad|Cantidad|88|n","saldo_lote|Saldo lote|96|n","responsable|Responsable|138","proveedor|Proveedor|135",
        "motivo|Motivo|150","operacion_id|Operación|96|n","solicitud_id|Solicitud|278|code");
      if(rows.Count==100){
        Button more=null;
        more=s.Tool("Cargar 100 anteriores",async r=>{
          var next=await api.Rows(path+"antes_de="+rows.Last().Id);
          format(next);s.Append(next);
          if(next.Count<100)more.Visibility=Visibility.Collapsed;
        },null,false,false,false);
      }
      s.Tool("Ver lotes",r=>ShowSheet("Lotes",(int)r.Number("medicamento_id")));
      return s;
    }
    async Task<Ledger> Alerts(){
      var a=await api.Send("alertas?dias=30");
      var stock=(await api.Rows("inventario")).ToDictionary(r=>r.Id);
      var rows=new List<Row>();
      foreach(var key in new[]{"vencidos","proximos","stock_bajo"}){
        foreach(var item in a.List(key)){
          int id=key=="stock_bajo"?item.Id:(int)item.Number("medicamento_id");
          if(!stock.ContainsKey(id))continue;
          Row p=stock[id];bool low=key=="stock_bajo";
          rows.Add(Row.Of("id",rows.Count+1,"medicamento_id",id,"nombre",p.Text("nombre"),"codigo_barras",p.Text("codigo_barras"),
            "concentracion",p.Text("concentracion"),"estado",low?"Stock bajo":key=="vencidos"?"Vencido":"Por vencer",
            "numero_lote",low?"—":item.Text("numero_lote"),"vence",low?"—":Rules.Day(item.Text("fecha_vencimiento")),
            "fecha_vencimiento",item.Text("fecha_vencimiento"),"cantidad",low?p.Number("disponible"):item.Number("cantidad"),
            "minimo",p.Number("stock_minimo")));
        }
      }
      var s=new Ledger(this,"Alertas",rows,"No hay alertas de existencias ni de vencimiento.","Buscar medicamento, código o lote");
      s.TitleDetail("Vencimientos hasta el "+Rules.Day(a.Text("hasta"))+"   ·   El stock bajo se calcula sobre las unidades disponibles.");
      s.Columns("estado|Alerta|110","nombre|Medicamento|200|bold","concentracion|Concentración|120","numero_lote|Lote|105|code",
        "vence|Vencimiento|118","cantidad|Unidades|88|n","minimo|Mínimo|84|n");
      s.Filter(new[]{"Todas las alertas","Vencido","Por vencer","Stock bajo"},(r,f)=>r.Text("estado")==f);
      s.Tool("Ver lotes",r=>ShowSheet("Lotes",(int)r.Number("medicamento_id")),null,true);
      s.Open(r=>ShowSheet("Lotes",(int)r.Number("medicamento_id")));
      return s;
    }
    async Task<Ledger> Catalogue(string page){
      bool providers=page=="Proveedores";
      string path=providers?"proveedores":"categorias";
      var rows=await api.Rows(path);
      var s=new Ledger(this,page,rows,"No hay registros en este catálogo.","Buscar en "+page.ToLowerInvariant());
      if(providers)s.Columns("nit|NIT|125|code","nombre|Proveedor|200|bold","telefono|Teléfono|140");
      else s.Columns("id|N.º|90","nombre|Categoría|200|bold");
      s.Tool(providers?"Categorías":"Proveedores",r=>ShowSheet(providers?"Categorías":"Proveedores"),null,false,true,false);
      if(api.Manager){
        s.Create(providers?"Nuevo proveedor":"Nueva categoría",()=>EditCatalogue(providers,null));
        s.Tool("Editar",r=>EditCatalogue(providers,r));s.Open(r=>EditCatalogue(providers,r));
      }
      return s;
    }
    async Task<Ledger> Users(){
      var rows=await api.Rows("usuarios");
      foreach(var r in rows){r["estado"]=Active(r)?"Activo":"Inactivo";r["perfil"]=Role(r.Text("rol"));}
      var s=new Ledger(this,"Usuarios",rows,"No hay usuarios.","Buscar por nombre, correo o perfil");
      s.Columns("nombre|Nombre|200|bold","correo|Correo|200","perfil|Perfil|140","estado|Estado|100");
      s.Filter(new[]{"Todos los estados","Activo","Inactivo"},(r,f)=>r.Text("estado")==f);
      s.Create("Nuevo usuario",NewUser);
      s.Tool("Cambiar estado",r=>Toggle("usuarios",r),r=>r.Id!=api.User.Id);
      return s;
    }
    async Task Toggle(string path,Row item){
      string verb=Active(item)?"Desactivar":"Activar";
      if(MessageBox.Show(this,"¿"+verb.ToLowerInvariant()+" «"+item.Text("nombre")+"»?",verb,MessageBoxButton.YesNo,
          MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
      await api.Send(path+"/"+item.Id+"/estado",Row.Of("activo",!Active(item)),"PATCH");
      await Saved(path=="usuarios"?"Usuarios":"Inventario","Estado actualizado.");
    }
  }
}
