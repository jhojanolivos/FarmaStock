using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FarmaStock {
  internal partial class Desk {
    sealed class Editor {
      readonly Desk owner;
      readonly Grid fields=new Grid();
      readonly StackPanel panel=new StackPanel{MaxWidth=860,Margin=new Thickness(0,0,18,18)};
      readonly WrapPanel actions=new WrapPanel{Margin=new Thickness(0,21,0,0)};
      int slot;
      Control first;
      public Editor(Desk window,string heading,string subtitle=""){
        owner=window;panel.Children.Add(Heading(heading));
        if(subtitle!="")Info(subtitle);
        fields.Margin=new Thickness(0,7,0,0);
        fields.ColumnDefinitions.Add(new ColumnDefinition());fields.ColumnDefinitions.Add(new ColumnDefinition());
        panel.Children.Add(fields);
      }
      public TextBlock Info(string text){
        var b=Label(text,15);b.Foreground=owner.ColorOf("Muted");
        b.Margin=new Thickness(0,12,0,0);panel.Children.Add(b);return b;
      }
      T Add<T>(T control,string label,bool full) where T:Control {
        if(first==null)first=control;
        var group=new StackPanel{Margin=new Thickness(0,14,18,0)};
        var caption=Label(label,14,true);caption.Margin=new Thickness(0,0,0,5);
        group.Children.Add(caption);group.Children.Add(Named(control,label));
        if(full && slot%2!=0)slot++;
        if(slot%2==0)fields.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        Grid.SetColumn(group,slot%2);Grid.SetRow(group,slot/2);
        if(full)Grid.SetColumnSpan(group,2);
        fields.Children.Add(group);slot+=full?2:1;
        return control;
      }
      public TextBox Input(string label,int max,string value="",bool full=false) {
        var box=Add(new TextBox{MaxLength=max,Text=value},label,full);
        box.TextChanged+=delegate{owner.editing=true;};return box;
      }
      public PasswordBox Secret(string label) {
        var box=Add(new PasswordBox{MaxLength=72},label,false);
        box.PasswordChanged+=delegate{owner.editing=true;};return box;
      }
      public ComboBox Choices(string label,List<Row> rows,int selected=0,bool full=false) {
        var combo=Add(new ComboBox(),label,full);
        foreach(var r in rows){
          var option=new ComboBoxItem{Content=r.Text("nombre"),Tag=r.Id};
          combo.Items.Add(option);if(r.Id==selected)combo.SelectedItem=option;
        }
        combo.SelectionChanged+=delegate{owner.editing=true;};return combo;
      }
      public Button Extra(string caption,Func<Task> action){
        var b=owner.ActionButton(caption,action);actions.Children.Add(b);return b;
      }
      public void Show(string submit,Func<Task> action,string activeTab=null){
        Ledger previous=owner.ledger;
        owner.editing=false;owner.ledger=null;
        owner.cancel=async delegate {
          if(!owner.CanLeave())return;
          if(previous==null){await owner.ShowSheet("Inventario");return;}
          owner.ledger=previous;owner.stage.Content=previous.View;owner.editing=false;
          owner.save=null;owner.cancel=null;owner.Highlight(owner.route);FocusLater(previous.Search);
        };
        owner.save=owner.ActionButton(submit,action,true);
        owner.save.ToolTip="Ctrl+Enter";
        actions.Children.Insert(0,owner.save);
        Extra("Cancelar",owner.cancel).ToolTip="Esc";
        panel.Children.Add(actions);
        owner.stage.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        if(activeTab!=null)owner.Highlight(activeTab);
        if(first!=null)FocusLater(first);
      }
    }
    static string Value(TextBox input) {
      var value=input.Text.Trim();if(value==""){
        FocusLater(input);
        throw new Problem("Completa el campo «"+System.Windows.Automation.AutomationProperties.GetName(input)+"».");
      }
      return value;
    }
    static int Choice(ComboBox input) {
      if(input.SelectedItem==null){FocusLater(input);throw new Problem("Selecciona "+System.Windows.Automation.AutomationProperties.GetName(input).ToLowerInvariant()+".");}
      return (int)((ComboBoxItem)input.SelectedItem).Tag;
    }
    async Task Product(Row current) {
      var categories=await api.Rows("categorias");
      bool fresh=current==null;
      var row=current??new Row();
      if(!fresh && !row.ContainsKey("categoria_id"))throw new Problem("Actualiza la lista antes de editar.");
      var f=new Editor(this,fresh?"Nuevo medicamento":"Editar medicamento");
      var name=f.Input("Nombre del medicamento",120,row.Text("nombre"));
      var barcode=f.Input("Código de barras",40,row.Text("codigo_barras"));
      var ingredient=f.Input("Principio activo",120,row.Text("principio_activo"));
      var concentration=f.Input("Concentración",60,row.Text("concentracion"));
      var presentation=f.Input("Presentación",80,row.Text("presentacion"));
      var category=f.Choices("Categoría",categories,fresh?0:(int)row.Number("categoria_id"));
      var min=f.Input("Stock mínimo",9,fresh?"0":row.Text("stock_minimo"));
      if(!fresh)f.Extra(Active(row)?"Desactivar":"Activar",async delegate{
        if(!editing)await Toggle("medicamentos",row);
        else throw new Problem("Guarda los cambios antes de modificar el estado.");
      });
      f.Show("Guardar medicamento",async delegate{
        var data=Row.Of("nombre",Value(name),"codigo_barras",Rules.Code(Value(barcode)),
          "principio_activo",Value(ingredient),"concentracion",Value(concentration),"presentacion",Value(presentation),
          "categoria_id",Choice(category),"stock_minimo",Rules.Quantity(Value(min),0,100000000));
        await api.Send(fresh?"medicamentos":"medicamentos/"+row.Id,data,fresh?"POST":"PUT");
        await Saved("Inventario","Medicamento guardado.");
      });
    }
    Task EditCatalogue(bool provider,Row record) {
      var item=record??new Row();string path=provider?"proveedores":"categorias";
      var f=new Editor(this,provider?(record==null?"Nuevo proveedor":"Editar proveedor"):
        (record==null?"Nueva categoría":"Editar categoría"));
      var name=f.Input("Nombre",provider?120:80,item.Text("nombre"),true);
      var nit=provider?f.Input("NIT",25,item.Text("nit")):null;
      var phone=provider?f.Input("Teléfono (opcional)",30,item.Text("telefono")):null;
      f.Show("Guardar",async delegate{
        var data=Row.Of("nombre",Value(name));
        if(provider){
          data.Add("nit",Rules.Code(Value(nit)));
          string tel=phone.Text.Trim();
          if(tel!="" && (!System.Text.RegularExpressions.Regex.IsMatch(tel,@"^[0-9+() .-]+$")||tel.Count(char.IsDigit)<7))
            throw new Problem("Revisa el número de teléfono.");
          data.Add("telefono",tel==""?null:tel);
        }
        await api.Send(record==null?path:path+"/"+item.Id,data,record==null?"POST":"PUT");
        await Saved(provider?"Proveedores":"Categorías","Registro guardado.");
      });
      return Task.CompletedTask;
    }
    async Task NewUser(){
      var roles=await api.Rows("roles");
      foreach(var role in roles)role["nombre"]=Role(role.Text("nombre"));
      var f=new Editor(this,"Nuevo usuario");
      var name=f.Input("Nombre",100);var mail=f.Input("Correo electrónico",160);
      var roleBox=f.Choices("Perfil",roles,0,true);
      var pass=f.Secret("Contraseña (mínimo 12 caracteres)");var confirm=f.Secret("Repetir contraseña");
      f.Show("Crear usuario",async delegate{
        if(pass.Password!=confirm.Password)throw new Problem("Las contraseñas no coinciden.");
        await api.Send("usuarios",Row.Of("nombre",Value(name),"correo",Rules.Email(mail.Text),
          "rol_id",Choice(roleBox),"password",Rules.Password(pass.Password,true)));
        await Saved("Usuarios","Usuario creado.");
      });
    }
    void Account(){
      var f=new Editor(this,"Mi cuenta",api.User.Text("nombre")+"   ·   "+Role(api.User.Text("rol"))+"   ·   "+api.User.Text("correo"));
      var old=f.Secret("Contraseña actual");
      var pass=f.Secret("Nueva contraseña (mínimo 12 caracteres)");
      var confirm=f.Secret("Repetir nueva contraseña");
      f.Extra("Cerrar sesión",delegate{if(CanLeave())LoginPage("");return Task.CompletedTask;});
      f.Show("Cambiar contraseña",async delegate{
        if(pass.Password!=confirm.Password)throw new Problem("Las contraseñas no coinciden.");
        await api.Send("auth/password",Row.Of("actual",Rules.Password(old.Password,false),"nueva",Rules.Password(pass.Password,true)),"PUT");
        LoginPage("Contraseña actualizada. Inicia sesión de nuevo.");
      },"Mi cuenta");
    }
  }
}
