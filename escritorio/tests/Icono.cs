using System.Drawing;
using System.IO;
using System.Drawing.Imaging;
class Icono {
  static void Main() {
    using(var img=new Bitmap(64,64))
    using(var g=Graphics.FromImage(img))
    using(var file=new BinaryWriter(File.Create("build/marca.ico")))
    using(var bytes=new MemoryStream()) {
      g.Clear(Color.FromArgb(13,61,55));
      using(var fill=new SolidBrush(Color.FromArgb(213,235,128))){
        g.FillRectangle(fill,23,8,18,48);
        g.FillRectangle(fill,8,23,48,18);
      }
      using(var line=new Pen(Color.FromArgb(13,61,55),4))g.DrawLine(line,12,52,52,12);
      img.Save(bytes,ImageFormat.Png);
      file.Write(new byte[]{0,0,1,0,1,0,64,64,0,0,1,0,32,0});
      file.Write((int)bytes.Length); file.Write(22); file.Write(bytes.ToArray());
    }
  }
}
