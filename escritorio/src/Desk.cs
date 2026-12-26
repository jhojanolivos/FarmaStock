using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Linq;

[assembly:AssemblyTitle("FarmaStock")]
[assembly:AssemblyDescription("Inventario de farmacia")]
[assembly:AssemblyVersion("1.0.0.0")]

namespace FarmaStock {
  internal partial class Desk : Window {
    readonly Api api;
    readonly Grid root=new Grid();
    readonly ContentControl stage=new ContentControl{HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch};
    readonly TextBlock notice=new TextBlock{TextWrapping=TextWrapping.Wrap,FontSize=14};
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(30)};
    TextBlock loginMessage,health,stamp;
    StackPanel tabs;
    Ledger ledger;
    string route="";
    int productId;
    bool busy,editing,checking;
    Button save;
    Func<Task> cancel;
    internal bool Busy {get{return busy;}}
    internal Grid Screen {get{return root;}}
    internal Ledger Sheet {get{return ledger;}}
    static object Resource(string name) {
      using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))return XamlReader.Load(stream);
    }
    internal Desk(Api service) {
      api=service;
      Title="FarmaStock  ·  Inventario de farmacia";
      Width=Math.Min(1220,SystemParameters.WorkArea.Width);
      Height=Math.Min(790,SystemParameters.WorkArea.Height);
      MinWidth=900;MinHeight=570;
      WindowStartupLocation=WindowStartupLocation.CenterScreen;
      Resources=(ResourceDictionary)Resource("Tema");
      FontFamily=new FontFamily("Segoe UI"); FontSize=14;
      Background=ColorOf("Paper"); Foreground=ColorOf("Ink");
      UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
      root.Background=Background;Content=root;
      PreviewKeyDown+=Shortcuts;
      timer.Tick+=AutoRefresh;
      Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){if(!CanLeave())e.Cancel=true;};
      Closed+=delegate{timer.Stop();api.Dispose();};
      LoginPage("");
    }
    Brush ColorOf(string key){return (Brush)FindResource(key);}
    public static TextBlock Label(string text,double size=14,bool bold=false) {
      return new TextBlock{Text=text,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    }
    public static TextBlock Heading(string text){
      var h=Label(text,29);h.FontFamily=new FontFamily("Georgia");return h;
    }
    public static T Named<T>(T control,string name) where T:FrameworkElement {
      AutomationProperties.SetName(control,name);return control;
    }
    static void FocusLater(Control c) { c.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>c.Focus())); }
    internal Button ActionButton(string title,Func<Task> action,bool main=false) {
      var b=new Button{Content=title,Margin=new Thickness(0,0,8,0)};
      if(main)b.Style=(Style)FindResource("Principal");
      b.Click+=delegate{Run(action);};
      return b;
    }
    void Message(string message,bool error=false) {
      var text=api.User==null?loginMessage:notice;
      text.Foreground=ColorOf(error?"Error":"Pine");
      text.Text=message;
      AutomationProperties.SetName(text,message);
    }
    internal async void Run(Func<Task> action) {
      if(busy)return;
      busy=true;
      var focused=Keyboard.FocusedElement as Control;
      root.IsEnabled=false;
      Cursor=Cursors.Wait;
      Message("Procesando…");
      try {
        await action();
        var msg=api.User==null?loginMessage:notice;
        if(msg.Text=="Procesando…")msg.Text="";
      }catch(Problem ex) {
        if(ex.Status==401 && api.User!=null)LoginPage("La sesión terminó. Vuelve a ingresar.");
        else Message(ex.Message,true);
      }catch(Exception ex) {
        System.Diagnostics.Trace.WriteLine(ex.GetType().Name);
        Message("No se pudo completar la operación. Revisa la conexión y los datos.",true);
      }finally{
        busy=false; Cursor=null;root.IsEnabled=true;
        if(focused!=null && focused.IsVisible && focused.IsEnabled && focused is Button)focused.Focus();
      }
    }
    internal void LoginPage(string message) {
      timer.Stop();api.Logout();ledger=null;save=null;cancel=null;editing=false;
      stage.Content=null;if(stage.Parent!=null)((Panel)stage.Parent).Children.Remove(stage);root.Children.Clear();route="";productId=0;
      var grid=(Grid)Resource("Acceso");root.Children.Add(grid);
      var email=(TextBox)grid.FindName("Email");
      var pass=(PasswordBox)grid.FindName("Password");
      var login=(Button)grid.FindName("Login");
      var ping=(Button)grid.FindName("Ping");
      health=(TextBlock)grid.FindName("Health");
      var address=(TextBlock)grid.FindName("Address");
      address.Text=api.Address;address.ToolTip=api.Address;
      loginMessage=(TextBlock)grid.FindName("LoginMessage");
      Message(message,true);
      login.Click+=delegate{Run(async delegate{
        string mail=Rules.Email(email.Text);
        await api.Login(mail,Rules.Password(pass.Password,false));
        pass.Clear();OpenSession();
        await Saved("Inventario","");
      });};
      ping.Click+=delegate{Check(health,ping);};
      Dispatcher.BeginInvoke(new Action(()=>Check(health,ping)));FocusLater(email);
    }
    async void Check(TextBlock info,Button ping) {
      ping.IsEnabled=false;
      info.Text="Comprobando conexión…";
      try {
        var r=await api.Send("health");
        info.Text="Servidor conectado  ·  "+(r.Text("motor")=="mysql"?"MySQL":"SQLite");
        info.Foreground=ColorOf("Pine");
      }catch(Exception){info.Text="Inicia el servidor de FarmaStock";info.Foreground=ColorOf("Error");}
      finally{ping.IsEnabled=true;}
    }
    void OpenSession() {
      root.Children.Clear();
      var shell=new DockPanel();root.Children.Add(shell);
      var top=new DockPanel{Background=ColorOf("Pine"),Height=64,LastChildFill=false};
      DockPanel.SetDock(top,Dock.Top);shell.Children.Add(top);
      var logo=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(22,0,23,0)};
      logo.Children.Add(new System.Windows.Shapes.Path{Data=(Geometry)FindResource("Mark"),Fill=ColorOf("Lime"),
        Width=28,Height=28,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center});
      var brand=Heading("FarmaStock");brand.FontSize=23;brand.Foreground=Brushes.White;
      brand.Margin=new Thickness(9,0,0,1);logo.Children.Add(brand);top.Children.Add(logo);
      tabs=new StackPanel{Orientation=Orientation.Horizontal};top.Children.Add(tabs);
      foreach(string item in new[]{"Inventario","Movimientos","Alertas","Catálogos","Usuarios","Mi cuenta"}) {
        if(item=="Usuarios" && !api.Admin)continue;
        var name=item;
        var tab=ActionButton(name,()=>Navigate(name));
        tab.Padding=new Thickness(10,4,10,1);tab.Margin=new Thickness();
        tab.BorderThickness=new Thickness(0,0,0,4);tab.BorderBrush=Brushes.Transparent;
        tab.Background=Brushes.Transparent;tab.Foreground=Brushes.White;
        tabs.Children.Add(tab);
      }
      var bottom=new DockPanel{Margin=new Thickness(22,8,22,8),MinHeight=25};
      DockPanel.SetDock(bottom,Dock.Bottom);shell.Children.Add(bottom);
      stamp=Label("",12);stamp.Foreground=ColorOf("Muted");
      DockPanel.SetDock(stamp,Dock.Right);bottom.Children.Add(stamp);
      notice.Text="";notice.Margin=new Thickness(0,0,15,0);
      if(notice.Parent!=null)((Panel)notice.Parent).Children.Remove(notice);
      bottom.Children.Add(notice);
      stage.Margin=new Thickness(22,18,22,0);shell.Children.Add(stage);
      timer.Start();UpdateStamp();
    }
    void UpdateStamp(){
      stamp.Text=api.User.Text("nombre")+"   /   "+Role(api.User.Text("rol"))+"      ·      "+DateTime.Now.ToString("HH:mm:ss");
      stamp.MaxWidth=380;stamp.TextWrapping=TextWrapping.NoWrap;stamp.TextTrimming=TextTrimming.CharacterEllipsis;
    }
    static string Role(string role) {
      return role=="farmaceutico"?"Farmacéutico":char.ToUpperInvariant(role[0])+role.Substring(1);
    }
    static string Tab(string page){
      if(page=="Lotes")return "Inventario";
      if(page=="Categorías"||page=="Proveedores")return "Catálogos";
      return page;
    }
    void Highlight(string page) {
      foreach(Button b in tabs.Children) {
        bool active=b.Content.ToString()==Tab(page);
        b.BorderBrush=active?ColorOf("Lime"):Brushes.Transparent;
        b.Foreground=active?ColorOf("Lime"):Brushes.White;
      }
    }
    bool CanLeave() {
      return !editing || MessageBox.Show(this,"Se perderán los cambios sin guardar. ¿Salir del formulario?",
        "FarmaStock",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    }
    async Task Navigate(string page) {
      if(!CanLeave())return;
      if(page=="Mi cuenta"){Account();return;}
      await ShowSheet(page=="Catálogos"?"Proveedores":page);
    }
    async void AutoRefresh(object sender,EventArgs args){
      if(checking || !IsActive || busy || ledger==null || route!="Inventario" || api.User==null)return;
      Ledger current=ledger;
      checking=true;
      try{
        var updated=await Inventory();
        if(busy || ledger!=current || api.User==null || !IsActive)return;
        bool changed=!current.SameAs(updated);
        if(changed && !current.View.IsKeyboardFocusWithin && !current.View.IsMouseOver){
          updated.Restore(current);ledger=updated;stage.Content=updated.View;
          Message("Se actualizaron las existencias.");
        }else if(changed){
          Message("Hay cambios de inventario. Pulsa F5 para consultarlos.");return;
        }
        UpdateStamp();
      }catch(Problem ex){
        if(!busy && ledger==current){
          if(ex.Status==401)LoginPage("La sesión terminó. Vuelve a ingresar.");
          else Message("Datos sin actualizar. Pulsa F5 para reintentar.",true);
        }
      }catch(Exception){if(!busy && ledger==current)Message("No se pudo actualizar el inventario.",true);}
      finally{checking=false;}
    }
    Task Refresh(){return ShowSheet(route,productId,true);}
    async Task ShowSheet(string page,int id=0,bool keep=false) {
      Ledger old=ledger;
      var next=await Load(page,id);
      if(keep && old!=null && old.Title==next.Title)next.Restore(old);
      ledger=next;stage.Content=next.View;
      route=page;productId=id;editing=false;cancel=null;save=null;
      Highlight(page);UpdateStamp();
      if(keep && old!=null && old.Table.IsKeyboardFocusWithin)FocusLater(ledger.Table);
      else if(!keep || (old!=null && old.Search.IsKeyboardFocusWithin))FocusLater(ledger.Search);
    }
    async Task Saved(string page,string message,int id=0) {
      editing=false;save=null;cancel=null;
      stage.Content=Label("Actualizando…");
      try {await ShowSheet(page,id);Message(message);}
      catch(Problem ex){
        if(ex.Status==401)throw;
        var retry=ActionButton("Volver a consultar",()=>ShowSheet(page,id),true);
        retry.HorizontalAlignment=HorizontalAlignment.Center;retry.VerticalAlignment=VerticalAlignment.Center;
        stage.Content=retry;
        Message(message+" No se pudo actualizar la vista.",true);
      }
    }
    void Shortcuts(object sender,KeyEventArgs e) {
      if(busy || api.User==null)return;
      bool ctrl=Keyboard.Modifiers==ModifierKeys.Control;
      if(ctrl && e.Key==Key.F && ledger!=null){ledger.Search.Focus();ledger.Search.SelectAll();}
      else if(e.Key==Key.F5 && ledger!=null)Run(Refresh);
      else if(e.Key==Key.Escape && cancel!=null)Run(cancel);
      else if(ctrl && e.Key==Key.Enter && save!=null && save.IsEnabled)save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
      else if(ctrl && e.Key==Key.N && ledger!=null && ledger.NewItem!=null)Run(ledger.NewItem);
      else if(ctrl && e.Key==Key.L && CanLeave())LoginPage("");
      else return;
      e.Handled=true;
    }
    [STAThread] static void Main() {
      try {
        var app=new Application();
        var endpoint=Environment.GetEnvironmentVariable("FARMASTOCK_API")??"http://127.0.0.1:3000/api";
        app.Run(new Desk(new Api(endpoint)));
      } catch(Exception e) {
        MessageBox.Show(e is Problem?e.Message:"No se pudo iniciar FarmaStock. Comprueba la instalación de .NET Framework.",
          "FarmaStock",MessageBoxButton.OK,MessageBoxImage.Error);
      }
    }
  }
}
