using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TinyLex {
    // The README animation uses real word and card renderers with a simulated taskbar.
    // No screenshot, local settings or personal desktop content is read.
    static class Demo {
        const int W=960, H=310, Bar=252;
        static readonly Color Paper=Art.Hex("F5FAFC"), Accent=Art.Hex("98F4D4");
        static Deck deck;
        static readonly GifBitmapEncoder Gif=new GifBitmapEncoder();
        static readonly List<int> Delays=new List<int>();

        static void Text(Graphics g,string text,float x,float y,float size,Color color,bool bold=false,string family="Microsoft YaHei UI") {
            using(var f=new Font(family,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(color))g.DrawString(text,f,brush,x,y,StringFormat.GenericTypographic);
        }
        static void Hill(Graphics g,int h1,int h2,int h3,string ink){
            using(var path=new GraphicsPath())using(var b=new SolidBrush(Art.Hex(ink))){
                path.AddBezier(0,h1,270,h1+53,325,h2-28,500,h2);
                path.AddBezier(500,h2,660,h2+32,790,h3-55,W,h3);
                path.AddLine(W,h3,W,Bar);path.AddLine(W,Bar,0,Bar);
                path.CloseFigure();g.FillPath(b,path);
            }
        }
        static void Desktop(Graphics g){
            using(var sky=new SolidBrush(Art.Hex("C0DCD8")))g.FillRectangle(sky,0,0,W,Bar);
            using(var sun=new SolidBrush(Art.Hex("FFF6D4")))g.FillEllipse(sun,819,32,68,68);
            Hill(g,98,120,112,"8BB8B9");Hill(g,187,143,177,"619598");Hill(g,212,219,193,"39747A");
            for(int i=1;i>=0;i--)
                using(var outline=new GraphicsPath())
                using(var panel=new SolidBrush(Art.Hex(i==0?"0C3238":"21555A"))){
                    int k=22*i;
                    outline.AddLine(0,0,433+k,0);
                    outline.AddBezier(433+k,0,340+k,116,488+k,173,400+k,Bar);
                    outline.AddLine(400+k,Bar,0,Bar);
                    outline.CloseFigure();g.FillPath(panel,outline);
                }
            using(var b=new SolidBrush(Art.Hex("1B252C")))g.FillRectangle(b,0,Bar,W,H-Bar);
            using(var p=new Pen(Art.Hex("A4B8BC"),2)){
                g.DrawLines(p,new[]{new Point(790,284),new Point(796,278),new Point(802,284)});
                g.DrawArc(p,814,272,26,26,229,82);
                g.DrawArc(p,819,277,16,16,229,82);
                g.DrawArc(p,824,282,6,6,229,82);
            }
            Text(g,"中",849,270,16,Paper);
            Text(g,"09:41",890,266,15,Paper,false,"Segoe UI");
            Text(g,"周一",894,284,12,Paper);
        }
        static void CursorShape(Graphics g,int x,int y,bool click){
            if(x<0)return;
            if(click)using(var ring=new Pen(Accent,2))g.DrawEllipse(ring,x-13,y-13,26,26);
            Point[] points={new Point(x,y),new Point(x+1,y+22),new Point(x+6,y+17),new Point(x+11,y+26),
                new Point(x+16,y+24),new Point(x+11,y+15),new Point(x+19,y+15)};
            g.FillPolygon(Brushes.White,points);
            using(var p=new Pen(Art.Hex("0F1E2B"),1.8f))g.DrawPolygon(p,points);
        }
        static Bitmap Frame(int phase,int x,int y,bool click){
            var pic=Art.ImageOf(W,H);
            using(var g=Art.Canvas(pic)){
                Desktop(g);
                string[] titles={"平时只显示英文","悬停查看释义","轻点切换单词","按下滚轮收藏","按 F8 一键隐藏","再按 F8 恢复"};
                string[] hints={"在任务栏留一个位置，每天多认识几个词。","中文、词性和例句一起看，移开就收起。","左键看下一个，滚轮向上回看。","星标亮起，单词就进了生词本。","隐藏时暂停换词，进度会保留。","接着上次的位置，继续学。"};
                using(var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                using(var logo=icon.ToBitmap())g.DrawImage(logo,new Rectangle(42,32,38,38));
                Text(g,"拾词",91,35,21,Paper,true);Text(g,"TinyLex",147,36,20,Accent,false,"Segoe UI Semibold");
                Text(g,titles[phase],41,94,33,Paper,true);
                Text(g,hints[phase],43,151,16,Paper);
                for(int i=0;i<titles.Length;i++){
                    using(var p=new Pen(i==phase?Accent:Color.FromArgb(84,Paper),4)){
                        p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,46+i*36,208,69+i*36,208);
                    }
                }
                int pos=phase<2?0:1;
                var e=deck.Words[pos];
                bool over=phase>=1&&phase<=3;
                if(phase!=4){
                    using(var word=Art.Word(new Size(161,43),1.30f,e.En,true,over,false)){
                        g.DrawImageUnscaled(word,555,259);
                    }
                    if(over)using(var card=Art.Card(1.28f,e,pos+1,deck.Words.Count,phase==3,false,94)){
                        g.DrawImageUnscaled(card,635-card.Width/2,Bar-card.Height);
                    }
                }
                CursorShape(g,x,y,click);
            }
            return pic;
        }
        static void Add(int phase,int x,int y,int ticks,bool click=false) {
            using(var frame=Frame(phase,x,y,click)) {
                var r=new Rectangle(0,0,W,H);
                var data=frame.LockBits(r,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
                var pixels=new int[W*H];
                try {Marshal.Copy(data.Scan0,pixels,0,pixels.Length);} finally {frame.UnlockBits(data);}
                var raw=BitmapSource.Create(W,H,96,96,System.Windows.Media.PixelFormats.Bgr32,null,pixels,W*4);
                var map=new BitmapPalette(raw,256);
                var indices=new byte[W*H];
                var cache=new Dictionary<int,byte>();
                var colors=map.Colors;
                for(int i=0;i<pixels.Length;i++){
                    int color=pixels[i];byte index;
                    if(!cache.TryGetValue(color,out index)){
                        var c=Color.FromArgb(color);
                        int best=Int32.MaxValue;
                        for(int j=0;j<colors.Count;j++){
                            var v=colors[j];int dr=c.R-v.R,dg=c.G-v.G,db=c.B-v.B;
                            int score=dr*dr+dg*dg+db*db;
                            if(score<best){best=score;index=(byte)j;}
                        }
                        cache[color]=index;
                    }
                    indices[i]=index;
                }
                var indexed=BitmapSource.Create(W,H,96,96,System.Windows.Media.PixelFormats.Indexed8,map,indices,W);
                Gif.Frames.Add(BitmapFrame.Create(indexed));
                Delays.Add(ticks);
            }
        }
        static void Animation(){
            Add(0,438,170,140);
            for(int i=1;i<9;i++){
                double t=(1-Math.Cos(Math.PI*i/9))/2;
                Add(0,438+(int)(232*t),170+(int)(109*t),6);
            }
            Add(1,670,279,195);
            Add(1,670,279,15,true);
            Add(2,670,279,165);
            Add(2,670,279,15,true);
            Add(3,670,279,172);
            Add(4,-1,0,125);
            Add(5,-1,0,140);
            using(var memory=new MemoryStream()){
                Gif.Save(memory);
                var bytes=memory.ToArray();
                int start=13+((bytes[10]&128)!=0?(3<<(1+(bytes[10]&7))):0);
                using(var file=File.Create(@"docs\demo.gif")){
                    file.Write(bytes,0,start);
                    var loop=new byte[]{33,255,11,78,69,84,83,67,65,80,69,50,46,48,3,1,0,0,0};
                    file.Write(loop,0,loop.Length);
                    // WPF omits frame timing. Wrap each encoded frame with its own delay.
                    foreach(int delay in Delays){
                        if(bytes[start]!=0x2C)throw new InvalidDataException("Unexpected GIF frame");
                        var control=new byte[]{0x21,0xF9,4,4,(byte)delay,(byte)(delay>>8),0,0};
                        file.Write(control,0,control.Length);
                        int flags=bytes[start+9];
                        int end=start+11+((flags&128)!=0?(3<<(1+(flags&7))):0);
                        while(bytes[end]!=0)end+=1+bytes[end];
                        end++;
                        file.Write(bytes,start,end-start);start=end;
                    }
                    file.WriteByte(0x3B);
                }
            }
        }
        [STAThread]static void Main() {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            deck=new Deck(Path.Combine("build","demo-data-"+Guid.NewGuid().ToString("N")));
            deck.Set=Deck.Ielts;
            Animation();
            using(var d=new DisplayDialog(deck,false)){
                d.ShowInTaskbar=false;d.Opacity=0;d.Show();
                using(var pic=new Bitmap(d.Width,d.Height)){
                    d.DrawToBitmap(pic,new Rectangle(Point.Empty,d.Size));
                    pic.Save(@"docs\display.png",ImageFormat.Png);
                }
                d.Close();
            }
            using(var p=new WordPreview(deck,false,1.78f){Width=1060,Height=364,BackColor=Color.White,Value=deck.View})
            using(var img=new Bitmap(p.Width,p.Height,PixelFormat.Format24bppRgb)){
                p.DrawToBitmap(img,new Rectangle(Point.Empty,p.Size));
                img.Save(@"installer\Preview.bmp",ImageFormat.Bmp);
            }
        }
    }
}
