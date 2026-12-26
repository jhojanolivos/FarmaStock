using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace FarmaStock {
  internal sealed class Ledger {
    readonly Desk owner;
    readonly List<Row> items;
    readonly Dictionary<Row,string> index=new Dictionary<Row,string>();
    readonly ListCollectionView view;
    readonly StackPanel top=new StackPanel{Orientation=Orientation.Horizontal};
    readonly WrapPanel tools=new WrapPanel();
    readonly ComboBox filter=new ComboBox{MinWidth=170,Margin=new Thickness(10,0,0,0)};
    readonly TextBlock empty=Desk.Label("",16);
    readonly TextBlock count=Desk.Label("",13);
    readonly string missing;
    Func<Row,string,bool> test;
    string sortKey="";
    bool descending;
    public readonly string Title;
    public readonly DockPanel View=new DockPanel();
    public readonly DataGrid Table=new DataGrid{AutoGenerateColumns=false,CanUserAddRows=false,IsReadOnly=true};
    public readonly TextBox Search=new TextBox{MinWidth=120,MaxLength=160};
    public Func<Task> NewItem {get;private set;}
    public Row Selected {get{return Table.SelectedItem as Row;}}
    public Ledger(Desk desk,string title,List<Row> data,string noData,string searchLabel) {
      owner=desk;Title=title;items=data;missing=noData;
      foreach(var row in data)Index(row);
      view=new ListCollectionView(items);Table.ItemsSource=view;
      var titleRow=new DockPanel{Margin=new Thickness(0,0,0,15)};
      DockPanel.SetDock(top,Dock.Right);titleRow.Children.Add(top);
      titleRow.Children.Add(Desk.Heading(title));AddTop(titleRow);
      var bar=new DockPanel{Margin=new Thickness(0,0,0,12)};
      var label=Desk.Label("Buscar",14,true);label.Margin=new Thickness(0,0,10,0);
      bar.Children.Add(label);
      Desk.Named(Search,searchLabel);Search.ToolTip=searchLabel+"  ·  Ctrl+F";
      var refresh=owner.ActionButton("Actualizar",owner.Reload);
      refresh.ToolTip="F5";refresh.Margin=new Thickness(10,0,0,0);
      DockPanel.SetDock(refresh,Dock.Right);bar.Children.Add(refresh);
      if(owner.CanExport && title!="Usuarios" && data.Count>0){
        var csv=owner.ActionButton("Exportar CSV",Export);
        csv.Margin=new Thickness(10,0,0,0);DockPanel.SetDock(csv,Dock.Right);bar.Children.Add(csv);
      }
      filter.Visibility=Visibility.Collapsed;Desk.Named(filter,"Filtrar "+title);
      DockPanel.SetDock(filter,Dock.Right);bar.Children.Add(filter);bar.Children.Add(Search);AddTop(bar);
      var footer=new DockPanel{Margin=new Thickness(0,12,0,0)};
      DockPanel.SetDock(footer,Dock.Bottom);View.Children.Add(footer);
      DockPanel.SetDock(count,Dock.Right);footer.Children.Add(count);footer.Children.Add(tools);
      var grid=new Grid();View.Children.Add(grid);
      grid.Children.Add(Desk.Named(Table,title));
      empty.HorizontalAlignment=HorizontalAlignment.Center;empty.IsHitTestVisible=false;
      empty.TextAlignment=TextAlignment.Center;empty.Margin=new Thickness(28,42,28,8);
      empty.Foreground=(Brush)owner.FindResource("Muted");grid.Children.Add(empty);
      Search.TextChanged+=delegate{Apply();};
      filter.SelectionChanged+=delegate{Apply();};
      Search.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
        if(e.Key==Key.Escape){Search.Clear();e.Handled=true;}
        if((e.Key==Key.Down||e.Key==Key.Enter) && Selected!=null){Table.Focus();Table.ScrollIntoView(Selected);e.Handled=true;}
      };
      Table.Sorting+=delegate(object sender,DataGridSortingEventArgs e){
        e.Handled=true;
        Sort(e.Column.SortMemberPath,e.Column.SortDirection==ListSortDirection.Ascending);
      };
      Apply();
    }
    public void TitleDetail(string description) {
      var t=Desk.Label(description,14); t.Margin=new Thickness(0,0,0,10);
      t.Foreground=(Brush)owner.FindResource("Muted");
      DockPanel.SetDock(t,Dock.Top);View.Children.Insert(1,t);
    }
    void Index(Row r) {index[r]=Rules.Key(string.Join(" ",r.Keys.Where(k=>k!="id" && !k.EndsWith("_id") && k!="activo").Select(k=>r.Text(k))));}
    void AddTop(UIElement element){DockPanel.SetDock(element,Dock.Top);View.Children.Add(element);}
    public void Filter(string[] choices,Func<Row,string,bool> predicate) {
      test=predicate;filter.Visibility=Visibility.Visible;filter.ItemsSource=choices;filter.SelectedIndex=0;
    }
    public void Columns(params string[] specs) {
      foreach(var spec in specs){
        string[] a=spec.Split('|');
        var style=new Style(typeof(TextBlock));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(9,0,9,0)));
        style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));
        style.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,new Binding("["+a[0]+"]")));
        if(a.Length>3 && a[3]=="n")style.Setters.Add(new Setter(TextBlock.TextAlignmentProperty,TextAlignment.Right));
        if(a.Length>3 && a[3]=="bold")style.Setters.Add(new Setter(TextBlock.FontWeightProperty,FontWeights.SemiBold));
        if(a.Length>3 && a[3]=="code")style.Setters.Add(new Setter(TextBlock.FontFamilyProperty,new FontFamily("Consolas")));
        if(a[0]=="estado"){
          foreach(var text in new[]{"Agotado","Vencido","Stock bajo","Inactivo"}){
            var warning=new DataTrigger{Binding=new Binding("[estado]"),Value=text};
            warning.Setters.Add(new Setter(TextBlock.ForegroundProperty,owner.FindResource("Error")));
            style.Triggers.Add(warning);
          }
        }
        Table.Columns.Add(new DataGridTextColumn{Header=a[1],Binding=new Binding("["+a[0]+"]"),
          MinWidth=int.Parse(a[2]),Width=new DataGridLength(a[2]=="200"?2:1,DataGridLengthUnitType.Star),
          SortMemberPath=a[0],ElementStyle=style,CanUserSort=true});
      }
    }
    public Button Tool(string title,Func<Row,Task> action,Func<Row,bool> enabled=null,bool main=false,bool upper=false,bool requiresRow=true) {
      var b=owner.ActionButton(title,()=>action(Selected),main);
      if(requiresRow && items.Count==0)b.Visibility=Visibility.Collapsed;
      if(upper){top.Children.Add(b);b.Margin=new Thickness(8,0,0,0);}
      else tools.Children.Add(b);
      Action enable=()=>b.IsEnabled=(!requiresRow || Selected!=null) && (enabled==null||enabled(Selected));
      Table.SelectionChanged+=delegate{enable();};enable();
      return b;
    }
    public void Create(string text,Func<Task> create) {
      NewItem=create;Tool(text,r=>create(),null,true,true,false).ToolTip="Ctrl+N";
    }
    public void Open(Func<Row,Task> action) {
      Table.MouseDoubleClick+=delegate(object sender,MouseButtonEventArgs e){
        if(Selected!=null && ItemsControl.ContainerFromElement(Table,e.OriginalSource as DependencyObject) is DataGridRow)
          owner.Run(()=>action(Selected));
      };
      Table.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
        if(e.Key==Key.Enter && Selected!=null){e.Handled=true;owner.Run(()=>action(Selected));}
      };
    }
    void Apply() {
      var current=Selected;
      var words=Rules.Key(Search.Text).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
      string choice=filter.SelectedItem as string;
      view.Filter=o=>{
        var r=(Row)o;
        return (filter.SelectedIndex<=0||test(r,choice)) && words.All(w=>index[r].Contains(w));
      };
      Table.SelectedItem=current!=null && view.Contains(current)?current:view.IsEmpty?null:view.GetItemAt(0);
      empty.Visibility=view.IsEmpty?Visibility.Visible:Visibility.Collapsed;
      empty.Text=items.Count==0?missing:"Sin coincidencias. Cambia la búsqueda o el filtro.";
      count.Text=view.Count+" de "+items.Count;
    }
    public void Append(List<Row> rows){
      foreach(var r in rows){Index(r);items.Add(r);}
      view.Refresh();Apply();
    }
    public bool SameAs(Ledger other){
      return items.Count==other.items.Count && items.Zip(other.items,(a,b)=>
        a.Id==b.Id && a.Count==b.Count && a.All(pair=>b.ContainsKey(pair.Key) && Equals(pair.Value,b[pair.Key]))).All(v=>v);
    }
    public void Restore(Ledger other) {
      Search.Text=other.Search.Text;
      if(other.filter.SelectedIndex>=0 && filter.Items.Contains(other.filter.SelectedItem))
        filter.SelectedItem=other.filter.SelectedItem;
      if(other.sortKey!="")Sort(other.sortKey,other.descending);
      if(other.Selected!=null){
        var same=view.Cast<Row>().FirstOrDefault(r=>r.Id==other.Selected.Id);
        if(same!=null){Table.SelectedItem=same;Table.ScrollIntoView(same);}
      }
      Search.CaretIndex=Search.Text.Length;
    }
    void Sort(string key,bool desc) {
      sortKey=key;descending=desc;
      foreach(var c in Table.Columns)c.SortDirection=c.SortMemberPath==key?
          (desc?ListSortDirection.Descending:ListSortDirection.Ascending):(ListSortDirection?)null;
      view.CustomSort=new CompareRows(key,desc);
    }
    sealed class CompareRows:IComparer {
      readonly string key;readonly int sign;
      public CompareRows(string column,bool reverse){key=column=="fecha_local"?"fecha":column=="vence"?"fecha_vencimiento":column;sign=reverse?-1:1;}
      public int Compare(object a,object b) {
        var x=(Row)a;var y=(Row)b;
        return sign*(x[key] is string || y[key] is string?
          StringComparer.CurrentCultureIgnoreCase.Compare(x.Text(key),y.Text(key)):Comparer.Default.Compare(x[key],y[key]));
      }
    }
    Task Export() {
      if(view.IsEmpty)throw new Problem("No hay registros visibles para exportar.");
      var dlg=new SaveFileDialog{Filter="Archivo CSV|*.csv",FileName="FarmaStock-"+DateTime.Today.ToString("yyyyMMdd")+".csv"};
      if(dlg.ShowDialog(owner)==true){
        var columns=Table.Columns.OrderBy(c=>c.DisplayIndex).ToList();
        using(var file=new StreamWriter(dlg.FileName,false,new UTF8Encoding(true))){
          file.WriteLine(string.Join(";",columns.Select(c=>Rules.Csv(c.Header.ToString()))));
          foreach(Row row in view)file.WriteLine(string.Join(";",columns.Select(c=>Rules.Csv(row.Text(c.SortMemberPath)))));
        }
        owner.Report("Se exportaron "+view.Count+" registros.");
      }
      return Task.CompletedTask;
    }
  }
}
