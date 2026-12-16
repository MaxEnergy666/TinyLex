using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Accessibility;
using Microsoft.Win32;

namespace TinyLex {
    internal static partial class Win {
        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT {
            public int Left, Top, Right, Bottom;
            public Rectangle Box {get {return Rectangle.FromLTRB(Left,Top,Right,Bottom);}}
        }
        [DllImport("user32.dll", CharSet=CharSet.Unicode)]
        internal static extern IntPtr FindWindow(string cls, string text);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)]
        internal static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string text);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr w, out RECT rect);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr w);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr w);
        [DllImport("user32.dll")] internal static extern IntPtr GetParent(IntPtr w);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Point pt);
        [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr w);
        [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(IntPtr h, uint obj, ref Guid guid, [MarshalAs(UnmanagedType.Interface)] out IAccessible target);
        [DllImport("oleacc.dll")] static extern int AccessibleChildren(IAccessible obj, int start, int n, [Out,MarshalAs(UnmanagedType.LPArray, SizeParamIndex=2)]object[] buffer, out int obtained);

        internal static Rectangle Bounds(IntPtr w) {
            RECT r; return w!=IntPtr.Zero && GetWindowRect(w, out r) ? r.Box : Rectangle.Empty;
        }
        internal static IntPtr Child(IntPtr p,string name) {
            return p==IntPtr.Zero ? IntPtr.Zero : FindWindowEx(p,IntPtr.Zero,name,null);
        }
        internal static float Scale(IntPtr w) {
            try {uint dpi=GetDpiForWindow(w); if (dpi>0) return dpi/96f;} catch (EntryPointNotFoundException) {}
            return 1f;
        }
        internal static bool Light() {
            try {
                return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",0))==1;
            } catch {return false;}
        }

        // Query only the coordinates of buttons. No titles, screenshots or process data.
        internal static int AvailableFrom(IntPtr list, Rectangle area) {
            Guid id=typeof(IAccessible).GUID;
            IAccessible container=null; int right=area.Left;
            object[] kids=null;
            try {
                if(AccessibleObjectFromWindow(list, unchecked((uint)-4),ref id,out container)!=0 || container==null) return area.Right;
                int count=container.accChildCount, got=0;
                if(count>600 || count<0) return area.Right;
                if(count==0) return area.Left;
                kids=new object[count];
                if(AccessibleChildren(container,0,count,kids,out got)<0 || got!=count) return area.Right;
                for(int i=0;i<got;i++) {
                    var item=kids[i] as IAccessible;
                    object child=item==null?kids[i]:(object)0;
                    int x,y,w,h; (item??container).accLocation(out x,out y,out w,out h,child);
                    Rectangle b = new Rectangle(x,y,w,h);
#if PROBE
                    Console.WriteLine("button {0}", b);
#endif
                    if(b.Width>0 && b.Height>0 && area.IntersectsWith(b)) right=Math.Max(right,b.Right);
                }
                return right;
            } catch (Exception e) {
#if PROBE
                Console.WriteLine(e.Message);
#else
                System.Diagnostics.Debug.WriteLine(e.Message);
#endif
                return area.Right;
            } finally {
                if(kids!=null) foreach(var kid in kids) if(kid!=null&&Marshal.IsComObject(kid)) Marshal.ReleaseComObject(kid);
                if(container!=null&&Marshal.IsComObject(container)) Marshal.ReleaseComObject(container);
            }
        }
    }
    internal struct BarSpot {
        internal const int TaskbarWidth=Appearance.DefaultWidth;
        internal IntPtr Parent, Shell;
        internal Rectangle Box;
        internal float Scale;
        internal bool Docked { get {return Parent!=IntPtr.Zero;} }
        internal bool Offscreen;
        internal static BarSpot Locate(bool floating,int wordWidth=TaskbarWidth) {
            BarSpot s=new BarSpot();
            IntPtr shell=s.Shell=Win.FindWindow("Shell_TrayWnd",null);
            IntPtr host=Win.Child(shell,"ReBarWindow32");
            IntPtr taskSwitch=Win.Child(host,"MSTaskSwWClass");
            IntPtr list=Win.Child(taskSwitch,"MSTaskListWClass");
            IntPtr tray=Win.Child(shell,"TrayNotifyWnd");
            Rectangle monitor=Screen.PrimaryScreen.Bounds,work=Screen.PrimaryScreen.WorkingArea;
            Rectangle bar=Win.Bounds(shell), a=Rectangle.Intersect(Win.Bounds(list),Win.Bounds(host));
            Rectangle t=Win.Bounds(tray);
            float z=s.Scale=Win.Scale(shell);
            int width=(int)Math.Round(wordWidth*z), margin=(int)Math.Round(7*z);
#if PROBE
            Console.WriteLine("monitor {0} work {1} shell {2} host {3} list {4} tray {5} dpi {6}",monitor,work,bar,Win.Bounds(host),a,t,z);
#endif
            if(!floating && a.Width>width && a.Height>=18*z && bar.Width>bar.Height && Win.IsWindowVisible(list)) {
                int r=Math.Min(a.Right, t.Width!=0 && t.Left>a.Left?t.Left:a.Right)-margin;
                int used=Win.AvailableFrom(list,a);
                if (r-width>=used+margin) {
                    s.Parent=host;
                    int h=Math.Min((int)Math.Round(32*z),a.Height);
                    s.Box=new Rectangle(r-width,a.Top+(a.Height-h)/2,width,h);
                    return s;
                }
            }
            s.Box=new Rectangle(work.Right-width-margin*2, work.Bottom-(int)Math.Round(32*z)-margin*2,width,(int)Math.Round(32*z));
            s.Offscreen=shell!=IntPtr.Zero && (!Win.IsWindowVisible(shell)||Rectangle.Intersect(bar,monitor).Height<8);
            return s;
        }
#if PROBE
        [STAThread] static void Main() {BarSpot s=Locate(false);Console.WriteLine("docked {0} rect {1}",s.Docked,s.Box);}
#endif
    }
}
