using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FarmaStock;

class Pruebas {
  static Desk desk;
  static int count;
  static string password;
  static void Assert(bool ok,string title){
    if(!ok)throw new Exception("Fallo: "+title+" | "+string.Join(" / ",Controls<TextBlock>().Select(x=>x.Text).Where(x=>x.Length>1).Take(40)));
    Console.WriteLine("OK "+(++count)+" "+title);
  }
  static IEnumerable<T> Children<T>(DependencyObject parent) where T:DependencyObject{
    for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
      var c=VisualTreeHelper.GetChild(parent,i);
      if(c is T)yield return (T)c;
      foreach(var child in Children<T>(c))yield return child;
    }
  }
  static IEnumerable<T> Controls<T>() where T:DependencyObject{return Children<T>(desk.Screen);}
  static T Field<T>(string name) where T:Control{
    var elem=Controls<T>().FirstOrDefault(x=>AutomationProperties.GetName(x)==name);
    if(elem==null)throw new Exception("No se encontró "+name+" / "+string.Join(" / ",Controls<TextBlock>().Select(t=>t.Text)));
    return elem;
  }
  static Button Find(string title){return Controls<Button>().FirstOrDefault(b=>(string)b.Content==title);}
  static async Task Click(string title){
    var b=Find(title);
    if(b==null || !b.IsEnabled)throw new Exception("Acción no disponible: "+title+" / "+string.Join(" / ",Controls<TextBlock>().Select(t=>t.Text)));
    b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for(int n=0;n<400 && desk.Busy;n++)await Task.Delay(50);
    if(desk.Busy)throw new TimeoutException();
    await Task.Delay(70);desk.UpdateLayout();
  }
  static void Type(string field,string value){Field<TextBox>(field).Text=value;}
  static void Render(string name){
    desk.UpdateLayout();var grid=desk.Screen;
    var bitmap=new RenderTargetBitmap((int)grid.ActualWidth,(int)grid.ActualHeight,96,96,PixelFormats.Pbgra32);
    bitmap.Render(grid);
    var png=new PngBitmapEncoder();
    png.Frames.Add(BitmapFrame.Create(bitmap));
    using(var file=File.Create("build/"+name+".png"))png.Save(file);
  }
  static async Task Login(int role){
    Type("Correo electrónico","prueba"+role+"@farmastock.test");
    Field<PasswordBox>("Contraseña").Password=password;
    await Click("Entrar");
    Assert(desk.Sheet!=null && desk.Sheet.Title=="Inventario","Inicio de sesión "+role);
  }
  static async Task Entry(string lot,int days,int amount){
    await Click("Entrada");
    Field<ComboBox>("Proveedor").SelectedIndex=0;
    Type("Número de lote",lot);Type("Vencimiento (DD/MM/AAAA)",DateTime.Today.AddDays(days).ToString("dd'/'MM'/'yyyy"));
    Type("Cantidad de unidades",amount.ToString());
    await Click("Confirmar entrada");
    Assert(desk.Sheet!=null,"Entrada "+lot);
  }
  static async Task Test(){
    await Task.Delay(400);Render("acceso");
    Assert(Rules.Key("Ácido")=="acido","Normalización");
    Assert(Rules.Csv("=1+1")=="\"'=1+1\"","CSV sin fórmula");
    var bad=false;
    try{new Api("http://hospital.test/api");}catch(Problem){bad=true;}
    Assert(bad,"HTTP remoto rechazado");
    Type("Correo electrónico","prueba1@farmastock.test");
    Field<PasswordBox>("Contraseña").Password=Guid.NewGuid().ToString();
    await Click("Entrar");
    Assert(desk.Sheet==null && Controls<TextBlock>().Any(x=>x.Text.Contains("Credenciales inválidas")),"Rechaza contraseña incorrecta");
    await Login(1);
    Assert(desk.Sheet.Table.Items.Count==0 && !Find("Entrada").IsEnabled && desk.Sheet.Table.Columns.Count==8,"Inventario vacío");
    Assert(Controls<TextBlock>().Any(t=>t.IsVisible && t.Text.Contains("Aún no hay medicamentos")),"Aviso inicial");Render("vacio");
    await Click("Catálogos");await Click("Nuevo proveedor");
    Type("Nombre","Proveedor de prueba");Type("NIT","12345678");await Click("Guardar");
    Assert(desk.Sheet.Table.Items.Count==1,"Alta de proveedor");
    await Click("Editar");Type("Nombre","Proveedor actualizado");await Click("Guardar");
    Assert(desk.Sheet.Selected.Text("nombre")=="Proveedor actualizado","Edición del proveedor");
    await Click("Categorías");await Click("Nueva categoría");Type("Nombre","Categoría temporal");await Click("Guardar");
    Assert(desk.Sheet.Table.Items.Cast<Row>().Any(r=>r.Text("nombre")=="Categoría temporal"),"Nueva categoría");
    await Click("Inventario");await Click("Nuevo medicamento");Render("formulario");
    await Click("Guardar medicamento");Assert(desk.Sheet==null,"Formulario incompleto bloqueado");
    Type("Nombre del medicamento","Ácido de prueba");Type("Código de barras","003451");
    Type("Principio activo","Compuesto");Type("Concentración","100 mg");Type("Presentación","Caja");
    Field<ComboBox>("Categoría").SelectedIndex=0;
    Type("Stock mínimo","15");await Click("Guardar medicamento");
    Assert(desk.Sheet!=null && desk.Sheet.Selected.Text("estado")=="Agotado","Medicamento creado y agotado");
    await Click("Editar");Type("Concentración","200 mg");await Click("Guardar medicamento");
    Assert(desk.Sheet.Selected.Text("concentracion")=="200 mg","Edición del medicamento");
    var filter=Field<ComboBox>("Filtrar Inventario");
    filter.SelectedItem="En stock";
    Assert(desk.Sheet.Table.Items.Count==0,"Filtro sin coincidencias");
    filter.SelectedItem="Agotado";
    Assert(desk.Sheet.Table.Items.Count==1,"Filtro por estado");
    await Entry("L2",70,20);await Entry("L1",7,5);
    Assert(desk.Sheet.Selected.Number("disponible")==25,"Existencias actualizadas");
    await Click("Salida");Type("Cantidad de unidades","35");await Click("Confirmar salida");
    Assert(desk.Sheet==null,"Bloqueo de salida excesiva");
    Type("Cantidad de unidades","8");Render("salida");await Click("Confirmar salida");
    Assert(desk.Sheet.Selected.Number("disponible")==17,"Salida FEFO");
    desk.Sheet.Search.Text="acido 003451";
    Assert(desk.Sheet.Table.Items.Count==1,"Búsqueda por varias palabras");
    desk.Sheet.Search.Text="inexistente";
    Assert(desk.Sheet.Table.Items.Count==0 && !Find("Entrada").IsEnabled,"Sin resultados");
    desk.Sheet.Search.Clear();
    await Click("Actualizar");Render("inventario");
    await Click("Ver lotes");
    Assert(desk.Sheet.Selected.Number("cantidad")==0 && desk.Sheet.Selected.Text("numero_lote")=="L1","Lote próximo consumido primero");
    desk.Sheet.Table.SelectedIndex=1;await Click("Dar de baja");
    Type("Cantidad de unidades","2");Type("Motivo de la baja","Prueba aislada");await Click("Confirmar baja");
    Assert(desk.Sheet.Selected.Number("disponible")==15,"Baja");
    await Click("Alertas");Assert(desk.Sheet.Table.Items.Count==1,"Alerta de mínimo");
    await Click("Movimientos");Assert(desk.Sheet.Table.Items.Count==5,"Historial de cinco movimientos");Render("historial");
    await Click("Usuarios");Assert(desk.Sheet.Table.Items.Count==2,"Administración real de usuarios");
    await Click("Nuevo usuario");Type("Nombre","Farmacéutico temporal");Type("Correo electrónico","prueba2@farmastock.test");
    Field<ComboBox>("Perfil").SelectedIndex=1;
    Field<PasswordBox>("Contraseña (mínimo 12 caracteres)").Password=password;
    Field<PasswordBox>("Repetir contraseña").Password=password;
    await Click("Crear usuario");
    Assert(desk.Sheet.Table.Items.Count==3,"Alta de usuario");
    await Click("Mi cuenta");await Click("Cerrar sesión");await Login(2);
    Assert(Find("Usuarios")==null && Find("Nuevo medicamento")!=null,"Permisos del farmacéutico");
    await Click("Mi cuenta");await Click("Cerrar sesión");await Login(3);
    Assert(Find("Usuarios")==null && Find("Nuevo medicamento")==null && Find("Editar")==null,"Permisos del auxiliar");
    Assert(desk.Sheet.Selected.Number("disponible")==15,"Saldo persistente al cambiar de usuario");
    await Click("Mi cuenta");
    Field<PasswordBox>("Contraseña actual").Password=password;
    password=Guid.NewGuid().ToString();
    Field<PasswordBox>("Nueva contraseña (mínimo 12 caracteres)").Password=password;
    Field<PasswordBox>("Repetir nueva contraseña").Password=password;
    await Click("Cambiar contraseña");await Login(3);
    Console.WriteLine("Validaciones correctas: "+count);
  }
  static async Task ReadOnly(){
    await Task.Delay(800);Render("acceso-mysql");
    Type("Correo electrónico",Console.ReadLine());
    Field<PasswordBox>("Contraseña").Password=Console.ReadLine();
    await Click("Entrar");
    if(desk.Sheet==null || desk.Sheet.Title!="Inventario")throw new Exception("No se pudo verificar el acceso de lectura.");
    Console.WriteLine("Acceso real, inventario y conexión comprobados sin escrituras.");
  }
  [STAThread] static int Main(string[] args){
    int code=1;
    try{
      password=Environment.GetEnvironmentVariable("TEST_PASS");
      bool readOnly=args.Length==1 && args[0]=="--solo-lectura";
      if(!readOnly && string.IsNullOrEmpty(password))throw new Exception("Usa tests/probar.mjs");
      var app=new Application();
      desk=new Desk(new Api(readOnly?"http://127.0.0.1:3000/api":Environment.GetEnvironmentVariable("TEST_URL")));
      desk.WindowStyle=WindowStyle.None;desk.Width=1120;desk.Height=690;
      desk.WindowStartupLocation=WindowStartupLocation.Manual;desk.Left=-6000;desk.Top=-6000;
      desk.ShowInTaskbar=false;desk.ShowActivated=false;
      desk.Loaded+=async delegate{try{if(readOnly)await ReadOnly();else await Test();code=0;}catch(Exception e){Console.WriteLine(readOnly?"Fallo de acceso en modo lectura.":e.ToString());}finally{if(code==0)desk.Close();else app.Shutdown(1);}};
      app.DispatcherUnhandledException+=delegate(object s,System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e){
        Console.WriteLine(e.Exception);e.Handled=true;app.Shutdown(1);code=1;
      };
      app.Run(desk);
    }catch(Exception e){Console.WriteLine(e);}
    return code;
  }
}
