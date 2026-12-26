using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace FarmaStock {
  internal class Row : Dictionary<string,object> {
    public Row() {}
    public Row(object item) : base((Dictionary<string,object>)item) {}
    public string Text(string key) {return ContainsKey(key) ? Convert.ToString(this[key],CultureInfo.InvariantCulture) : "";}
    public long Number(string key) {return Convert.ToInt64(this[key],CultureInfo.InvariantCulture);}
    public int Id {get{return (int)Number("id");}}
    public List<Row> List(string key) {return ((object[])this[key]).Select(x=>new Row(x)).ToList();}
    public static Row Of(params object[] fields) {
      var r=new Row();
      for(int i=0;i<fields.Length;i+=2)r.Add((string)fields[i],fields[i+1]);
      return r;
    }
  }

  internal sealed class Problem : Exception {
    public readonly int Status;
    public Problem(string text,int status=0) : base(text){Status=status;}
  }

  internal sealed class Api : IDisposable {
    readonly HttpClient http;
    readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=16777216,RecursionLimit=30};
    string token;
    public Row User {get;private set;}
    public bool Manager {get{return User!=null && User.Number("rol_id")<=2;}}
    public bool Admin {get{return User!=null && User.Number("rol_id")==1;}}
    public string Address {get{return http.BaseAddress.ToString().TrimEnd('/');}}
    public Api(string address) {
      Uri uri;
      if(!Uri.TryCreate(address.TrimEnd('/')+"/",UriKind.Absolute,out uri) ||
         (uri.Scheme!="https" && !(uri.Scheme=="http" && uri.IsLoopback)) ||
         uri.UserInfo!="" || uri.Query!="" || uri.Fragment!="")
        throw new Problem("Usa HTTPS o la dirección local de la API.");
      http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=!uri.IsLoopback}){
        BaseAddress=uri,Timeout=TimeSpan.FromSeconds(14),MaxResponseContentBufferSize=16777216};
    }
    public async Task Login(string email,string password) {
      Logout();
      Row r=await Send("auth/login",Row.Of("correo",email,"password",password));
      User=new Row(r["usuario"]);token=r.Text("token");
      if(string.IsNullOrEmpty(token)){Logout();throw new Problem("El servidor no devolvió una sesión válida.");}
    }
    public void Logout(){token=null; User=null;}
    public void Dispose(){Logout();http.Dispose();}
    public async Task<List<Row>> Rows(string path) {
      var result=await Request("GET",path,null) as object[];
      if(result==null)throw new Problem("Respuesta inesperada al consultar los registros.");
      return result.Select(x=>new Row(x)).ToList();
    }
    public async Task<Row> Send(string path,Row body=null,string method=null) {
      object result=await Request(method??(body==null?"GET":"POST"),path,body);
      return result==null?new Row():new Row(result);
    }
    async Task<object> Request(string method,string path,Row body) {
      try {
        using(var req=new HttpRequestMessage(new HttpMethod(method),path)) {
          if(token!=null)req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
          if(body!=null)req.Content=new StringContent(json.Serialize(body),Encoding.UTF8,"application/json");
          using(var response=await http.SendAsync(req)) {
            var raw=await response.Content.ReadAsStringAsync();
            int code=(int)response.StatusCode;
            if(code==204)return null;
            if(raw.Length==0 || response.Content.Headers.ContentType==null ||
                response.Content.Headers.ContentType.MediaType!="application/json")
              throw new Problem("El servidor no respondió en el formato esperado.",code);
            var result=json.DeserializeObject(raw);
            if(!response.IsSuccessStatusCode){
              var error=new Row(result);
              string msg=error.Text("error");
              if(error.ContainsKey("campos"))msg+=" · "+string.Join(", ",error.List("campos").Select(x=>x.Text("campo").Replace('_',' ')));
              throw new Problem(msg==""?"Solicitud rechazada por el servidor.":msg,code);
            }
            return result;
          }
        }
      } catch(TaskCanceledException) { throw new Problem("El servidor tardó demasiado. Comprueba la conexión."); }
        catch(HttpRequestException) { throw new Problem("Sin conexión con la API. Comprueba que el servidor esté encendido."); }
    }
  }
}
