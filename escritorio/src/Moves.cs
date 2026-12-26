using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace FarmaStock {
  internal partial class Desk {
    async Task Move(string kind,Row product,Row lot=null){
      bool entry=kind=="Entrada",remove=kind=="Baja";
      string path=entry?"entradas":remove?"bajas":"salidas";
      var suppliers=entry?await api.Rows("proveedores"):null;
      if(entry && suppliers.Count==0)throw new Problem(api.Manager?
        "Crea un proveedor en Catálogos antes de registrar una entrada.":"Solicita el registro de un proveedor antes de la entrada.");
      var lots=await api.Rows("lotes?medicamento_id="+product.Id);
      string day=(await api.Send("health")).Text("fecha");
      var editor=new Editor(this,remove?"Baja de lote":entry?"Entrada de inventario":"Salida de inventario",
        product.Text("nombre")+"   ·   "+product.Text("concentracion")+"   ·   "+product.Text("presentacion")+"   ·   "+product.Text("codigo_barras"));
      if(remove)editor.Info("Lote "+lot.Text("numero_lote")+"   /   "+lot.Text("cantidad")+" unidades físicas");
      if(entry)foreach(var p in suppliers)p["nombre"]=p.Text("nombre")+"   ·   "+p.Text("nit");
      ComboBox supplier=entry?editor.Choices("Proveedor",suppliers,0,true):null;
      var number=entry?editor.Input("Número de lote",60):null;
      var expires=entry?editor.Input("Vencimiento (DD/MM/AAAA)",10):null;
      var units=editor.Input("Cantidad de unidades",7);
      var reason=entry?null:editor.Input(remove?"Motivo de la baja":"Motivo (opcional)",200);
      if(!entry && !remove){
        var preview=editor.Info("Disponibles al consultar el inventario   ·   "+product.Text("disponible"));
        units.TextChanged+=delegate{
          try {preview.Text="Salida prevista por vencimiento   ·   "+Rules.Fefo(lots,day,Rules.Quantity(units.Text));}
          catch(Problem ex){preview.Text=ex.Message;}
        };
      }
      // Al perder la conexión se conserva el cuerpo exacto junto a su UUID.
      Row pending=null;
      var status=editor.Info("");
      status.Visibility=System.Windows.Visibility.Collapsed;
      editor.Show("Confirmar "+kind.ToLowerInvariant(),async delegate{
        if(pending==null) {
          int n=Rules.Quantity(units.Text);
          var data=Row.Of("medicamento_id",product.Id,"cantidad",n,"solicitud_id",Guid.NewGuid().ToString());
          if(entry){
            data.Add("proveedor_id",Choice(supplier));
            data.Add("numero_lote",Rules.Code(Value(number)));
            data.Add("fecha_vencimiento",Rules.Date(expires.Text,day));
          } else if(remove) {
            if(n>lot.Number("cantidad"))throw new Problem("La baja supera la cantidad física del lote.");
            data.Add("lote_id",lot.Id);data.Add("motivo",Value(reason));
          } else {
            Rules.Fefo(lots,day,n);
            if(reason.Text.Trim()!="")data.Add("motivo",Value(reason));
          }
          pending=data;
        }
        Row result;
        try {result=await api.Send(path,pending);}
        catch(Problem e){
          if(e.Status==0 || e.Status>=500) {
            foreach(var input in new Control[]{number,expires,units,reason,supplier})
              if(input!=null)input.IsEnabled=false;
            save.Content="Reintentar operación";
            status.Visibility=System.Windows.Visibility.Visible;
            status.Text="Resultado sin confirmar. Reintenta aquí para evitar duplicados o revisa el historial antes de registrar otra operación.";
          }else{
            foreach(var input in new Control[]{number,expires,units,reason,supplier})
              if(input!=null)input.IsEnabled=true;
            pending=null;save.Content="Confirmar "+kind.ToLowerInvariant();status.Text="";
          }
          throw;
        }
        var detail=string.Join("   ·   ",result.List("detalle").Select(r=>r.Text("numero_lote")+" × "+r.Text("cantidad")));
        await Saved("Inventario",kind+" registrada   /   Operación "+result.Text("operacion_id")+"   ·   "+detail);
      });
    }
  }
}
