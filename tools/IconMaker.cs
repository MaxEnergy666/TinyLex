using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class TinyLexIcon {
    static GraphicsPath Box(float x,float y,float w,float h,float r){
        GraphicsPath p=new GraphicsPath();float d=r*2;
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    static byte[] Pixel(int n) {
        using(var img=new Bitmap(n,n))
        using(var g=Graphics.FromImage(img))using(var memory=new MemoryStream()) {
            g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.Transparent);
            g.ScaleTransform(n/64f,n/64f);
            using(var field=Box(2,2,60,60,15))
            using(var ink=new LinearGradientBrush(new Point(8,3),new Point(56,63),Color.FromArgb(23,120,110),Color.FromArgb(13,44,59)))
                g.FillPath(ink,field);
            using(var book=new GraphicsPath()) {
                book.AddBezier(12,17,18,16,24,17,30.5f,21);book.AddLine(30.5f,21,30.5f,49);
                book.AddBezier(30.5f,49,24,45,18,44,12,45);book.CloseFigure();
                g.FillPath(Brushes.White,book);
            }
            using(var book=new GraphicsPath())using(var mint=new SolidBrush(Color.FromArgb(158,244,206))) {
                book.AddBezier(33.5f,21,40,17,46,16,52,17);book.AddLine(52,17,52,45);
                book.AddBezier(52,45,46,44,40,45,33.5f,49);book.CloseFigure();g.FillPath(mint,book);
            }
            using(var mark=new SolidBrush(Color.FromArgb(15,83,81)))
                g.FillPolygon(mark,new[]{new PointF(41,15),new PointF(47,15),new PointF(47,32),new PointF(44,29),new PointF(41,32)});
            img.Save(memory,ImageFormat.Png);return memory.ToArray();
        }
    }
    static void Main() {
        int[] sizes={16,24,32,48,64,128,256};var frames=Array.ConvertAll(sizes,Pixel);
        using(var b=new BinaryWriter(File.Create("TinyLex.ico"))) {
            b.Write((short)0);b.Write((short)1);b.Write((short)sizes.Length);int offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++){
                b.Write((byte)sizes[i]);b.Write((byte)sizes[i]);b.Write((short)0);b.Write((short)1);b.Write((short)32);
                b.Write(frames[i].Length);b.Write(offset);offset+=frames[i].Length;
            }
            foreach(var frame in frames)b.Write(frame);
        }
    }
}
