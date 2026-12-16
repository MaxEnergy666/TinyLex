using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.ComponentModel;

namespace TinyLex {
    internal static partial class Win {
        [StructLayout(LayoutKind.Sequential, Pack=1)]
        internal struct BLEND { public byte Op, Flags, Alpha, Format; }
        [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll", SetLastError=true)] internal static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,IntPtr dstPt,ref Size size, IntPtr src,ref Point origin,uint key,ref BLEND bf,uint flags);
        [DllImport("user32.dll")] internal static extern bool ScreenToClient(IntPtr h, ref Point p);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h, IntPtr after, int x,int y,int width,int height, uint flags);
        [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr h,int state);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr h,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int n);
        internal static bool FullScreen() {
            IntPtr h=GetForegroundWindow();
            if(h==IntPtr.Zero || IsIconic(h) || !Bounds(h).Contains(Screen.PrimaryScreen.Bounds)) return false;
            var sb=new System.Text.StringBuilder(200); GetClassName(h,sb,sb.Capacity);
            return sb.ToString()!="WorkerW" && sb.ToString()!="Progman" && sb.ToString()!="Shell_TrayWnd";
        }
        internal static void Upload(IntPtr w,Bitmap img,byte alpha) {
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero),h=IntPtr.Zero,old=IntPtr.Zero;
            try {
                h=img.GetHbitmap(Color.FromArgb(0)); old=SelectObject(dc,h);
                Size s=img.Size; Point start=Point.Empty;
                BLEND blend=new BLEND {Alpha=alpha,Format=1};
                if(!UpdateLayeredWindow(w,IntPtr.Zero,IntPtr.Zero,ref s,dc,ref start,0,ref blend,2))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            } finally {
                if(old!=IntPtr.Zero)SelectObject(dc,old);
                if(h!=IntPtr.Zero)DeleteObject(h);
                if(dc!=IntPtr.Zero)DeleteDC(dc);
            }
        }
    }

    // A real WS_CHILD when a classic taskbar has space, otherwise a non-activating top-level window.
    internal sealed class Surface : NativeWindow, IDisposable {
        public readonly IntPtr ParentHandle;
        public Action<int,int> Input;
        public bool Alive {get{return Handle!=IntPtr.Zero && Win.IsWindow(Handle);}}
        public bool Visible {get{return Alive&&Win.IsWindowVisible(Handle);}}
        public Surface(IntPtr parent, bool tip) {
            ParentHandle=parent;
            var c=new CreateParams();
            c.Parent=parent;
            c.Caption=tip?"拾词 · 释义":"拾词 · 随手记";
            c.Style=parent==IntPtr.Zero?unchecked((int)0x80000000):0x44000000;
            c.ExStyle=0x08080080 | (tip?0x20:0) | (parent==IntPtr.Zero?8:4);
            c.X=0;c.Y=0;c.Width=1;c.Height=1;
            CreateHandle(c);
        }
        public void Position(Rectangle rect) {
            Point p=rect.Location;
            if(ParentHandle!=IntPtr.Zero) Win.ScreenToClient(ParentHandle,ref p);
            Win.SetWindowPos(Handle,ParentHandle==IntPtr.Zero?new IntPtr(-1):IntPtr.Zero,p.X,p.Y,rect.Width,rect.Height,0x10|0x200);
        }
        public void Paint(Rectangle rect,Bitmap bitmap,byte alpha=255) {
            using(bitmap) {
                if(!Alive)return;
                Position(rect);
                Win.Upload(Handle,bitmap,alpha);
                Win.ShowWindow(Handle,8);
            }
        }
        public void Hide() {if(Alive) Win.ShowWindow(Handle,0);}
        public void Dispose() {Input=null;if(Alive)DestroyHandle();}
        protected override void WndProc(ref Message m) {
            switch(m.Msg) {
                case 0x21: m.Result=new IntPtr(3); return; // MA_NOACTIVATE
                case 0x20: Cursor.Current=Cursors.Hand;m.Result=new IntPtr(1);return;
                case 0x84: m.Result=new IntPtr(1);return;
                case 0x200: case 0x202: case 0x205: case 0x208: case 0x20A:
                    if(Input!=null) Input(m.Msg,unchecked((short)(m.WParam.ToInt64()>>16)));return;
                case 0x201: case 0x204: case 0x207:case 0x7B:return;
            }
            base.WndProc(ref m);
        }
    }

    internal static class Art {
        internal static Color Hex(string rgb){return ColorTranslator.FromHtml("#"+rgb);}
        internal static GraphicsPath Round(RectangleF box,float radius) {
            var p=new GraphicsPath();float d=radius*2;
            p.AddArc(box.Left,box.Top,d,d,180,90);p.AddArc(box.Right-d,box.Top,d,d,270,90);
            p.AddArc(box.Right-d,box.Bottom-d,d,d,0,90);p.AddArc(box.Left,box.Bottom-d,d,d,90,90);
            p.CloseFigure(); return p;
        }
        static void Panel(Graphics g,RectangleF box,float radius,Color fill,Color edge) {
            using(var shape=Round(box,radius)) using(var brush=new SolidBrush(fill)) {
                g.FillPath(brush,shape);
                if(edge.A>0) using(var pen=new Pen(edge,1f))g.DrawPath(pen,shape);
            }
        }
        internal static Bitmap ImageOf(int w,int h) {return new Bitmap(w,h,PixelFormat.Format32bppPArgb);}
        internal static Graphics Canvas(Bitmap pic) {
            var g=Graphics.FromImage(pic);g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            return g;
        }
        static void Label(Graphics g,string text,string family,float size,RectangleF box,Color ink,
                          StringAlignment align,bool wrap,float minPx) {
            using(var brush=new SolidBrush(ink))
            using(var fmt=new StringFormat()) {
                fmt.Alignment=align;fmt.LineAlignment=StringAlignment.Center;
                fmt.FormatFlags=wrap?StringFormatFlags.LineLimit:StringFormatFlags.NoWrap;
                fmt.Trimming=StringTrimming.EllipsisCharacter;
                for(;;size-=0.5f) {
                    using(var f=new Font(family,size,FontStyle.Regular,GraphicsUnit.Pixel)) {
                        if(size>minPx) {
                            if(!wrap && g.MeasureString(text,f).Width>box.Width)continue;
                            if(wrap && g.MeasureString(text,f,(int)box.Width).Height>box.Height+1)continue;
                        }
                        g.DrawString(text,f,brush,box,fmt); break;
                    }
                }
            }
        }
        const string Semi="Segoe UI Semibold", Regular="Segoe UI", Cn="Microsoft YaHei UI";
        internal static Bitmap Word(Size s, float z, string word,bool dock,bool hover,bool light,float fontPixels=Appearance.DefaultFont/10f) {
            Bitmap pic=ImageOf(s.Width,s.Height);
            using(Graphics g=Canvas(pic)) {
                g.Clear(Color.Transparent);
                if(dock) {
                    // Keep an invisible yet clickable hit surface behind the letters.
                    using(var b=new SolidBrush(Color.FromArgb(2,120,120,120)))g.FillRectangle(b,0,0,s.Width,s.Height);
                }
                if(hover||!dock) Panel(g,new RectangleF(1,1,s.Width-2,s.Height-2),7*z,
                    dock?Color.FromArgb(light?20:24,light?Color.Black:Color.White):Color.FromArgb(242,Hex(light?"F5F7FA":"232930")),
                    dock?Color.Transparent:Color.FromArgb(65,Color.Gray));
                Color ink=Hex(light?(hover?"006451":"1C2834"):(hover?"9BE6CE":"F0F3F5"));
                Label(g,word,Semi,Math.Min(fontPixels*z,s.Height*.70f),new RectangleF(4*z,-z,s.Width-8*z,s.Height),
                    ink,StringAlignment.Center,false,7f*z);
            }
            return pic;
        }
        // Scale the card's layout and text before rasterization, independently of the taskbar label.
        internal static Bitmap Card(float z,Entry e,int pos,int total,bool saved,bool light,int scalePercent=Appearance.DefaultScale) {
            z*=scalePercent/100f;
            int w=308+(e.En.Length>=14?36:0)+(total>=1000?12:0);
            int h=String.IsNullOrWhiteSpace(e.Example)?99:(e.Example.Length>57?181:158);
            int counter=total>=1000?94:80;
            var bmp=ImageOf((int)Math.Ceiling(w*z),(int)Math.Ceiling(h*z));
            using(var g=Canvas(bmp)) {
                g.Clear(Color.Transparent);g.ScaleTransform(z,z);
                Color bg=Hex(light?"FDFEFD":"20272E"),main=Hex(light?"192C35":"F4F8FA"),
                      soft=Hex(light?"536573":"BAC7D0"),mint=Hex(light?"05725F":"89E0C5"),
                      line=Hex(light?"E2E8E6":"35414B");
                for(int i=5;i>0;i--)Panel(g,new RectangleF(6-i,8-i,w-12+2*i,h-14+2*i),12+i,Color.FromArgb(8,0,0,0),Color.Transparent);
                Panel(g,new RectangleF(6,5,w-12,h-14),12,bg,Hex(light?"D9E3DF":"414C55"));
                Label(g,e.En,Semi,21,new RectangleF(21,14,w-43-counter,32),main,StringAlignment.Near,false,12);
                Label(g,(saved?"★  ":"")+pos.ToString()+" / "+total,Semi,11.5f,new RectangleF(w-23-counter,17,counter,24),saved?mint:soft,StringAlignment.Far,false,9);
                int off=0;
                if(e.Part.Length>0) {
                    off=45;
                    Panel(g,new RectangleF(23,55,37,21),6,Hex(light?"DFF4EB":"1F433E"),Color.Transparent);
                    Label(g,e.Part,Semi,12,new RectangleF(23,54,37,22),mint,StringAlignment.Center,false,9);
                }
                Label(g,e.Zh,Cn,15,new RectangleF(21+off,45,w-44-off,40),main,StringAlignment.Near,true,11);
                if(h>100) {
                    using(var p=new Pen(line,1))g.DrawLine(p,24,92,w-24,92);
                    Label(g,e.Example,Regular,14,new RectangleF(21,96,w-42,h-112),soft,StringAlignment.Near,true,11);
                }
            }
            return bmp;
        }
    }
}
