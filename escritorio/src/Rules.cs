using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace FarmaStock {
  internal static class Rules {
    public static string Key(string value) {
      var chars=value.ToLowerInvariant().Normalize(NormalizationForm.FormD);
      return new string(chars.Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray());
    }
    public static string Email(string email) {
      email=email.Trim();
      if(email.Length>160 || !Regex.IsMatch(email,@"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
        throw new Problem("Verifica la dirección de correo.");
      return email;
    }
    public static string Password(string value,bool fresh) {
      if(String.IsNullOrWhiteSpace(value))throw new Problem("Escribe la contraseña.");
      if(fresh && value.Length<12)throw new Problem("La contraseña nueva debe tener al menos 12 caracteres.");
      if(Encoding.UTF8.GetByteCount(value)>72)throw new Problem("La contraseña supera el máximo de 72 bytes.");
      return value;
    }
    public static int Quantity(string value,int min=1,int max=1000000) {
      int n;
      if(!int.TryParse(value.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out n)||n<min||n>max)
        throw new Problem("Ingresa un número entero entre "+min+" y "+max+".");
      return n;
    }
    public static string Code(string value) {
      if(!Regex.IsMatch(value,@"^[a-zA-Z0-9._/-]+$"))
        throw new Problem("Usa letras sin tilde, números, punto, barra o guion en el código.");
      return value.ToUpperInvariant();
    }
    public static string Date(string value,string today) {
      DateTime d;
      if(!DateTime.TryParseExact(value.Trim(),"dd/MM/yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out d))
        throw new Problem("Escribe una fecha válida en formato DD/MM/AAAA.");
      string iso=d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
      if(string.CompareOrdinal(iso,today)<0)throw new Problem("El lote ya está vencido.");
      return iso;
    }
    public static string Day(string iso) {
      return DateTime.ParseExact(iso,"yyyy-MM-dd",CultureInfo.InvariantCulture).ToString("dd/MM/yyyy",CultureInfo.InvariantCulture);
    }
    public static string LocalTime(string utc) {
      DateTime time=DateTime.ParseExact(utc,"yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal);
      return TimeZoneInfo.ConvertTimeFromUtc(time,TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time")).ToString("dd/MM/yyyy HH:mm",CultureInfo.InvariantCulture);
    }
    public static string Csv(string value) {
      if(Regex.IsMatch(value,@"^\s*[=+\-@\t\r\n]"))value="'"+value;
      return "\""+value.Replace("\"","\"\"")+"\"";
    }
    public static string StockState(Row p) {
      if(p.Number("activo")==0)return "Inactivo";
      long n=p.Number("disponible");
      return n==0?"Agotado":n<=p.Number("stock_minimo")?"Stock bajo":"En stock";
    }
    public static string Fefo(IEnumerable<Row> lots,string day,int amount) {
      var pieces=new List<string>();
      foreach(var l in lots.Where(x=>x.Number("cantidad")>0 && String.CompareOrdinal(x.Text("fecha_vencimiento"),day)>=0)
                            .OrderBy(x=>x.Text("fecha_vencimiento")).ThenBy(x=>x.Id)) {
        int n=(int)Math.Min(amount,l.Number("cantidad"));
        pieces.Add(l.Text("numero_lote")+" × "+n);
        amount-=n;if(amount==0)return string.Join("   ·   ",pieces);
      }
      throw new Problem("Existencias vigentes insuficientes.");
    }
  }
}
