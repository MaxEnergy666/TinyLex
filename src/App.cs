using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Timer=System.Windows.Forms.Timer;

[assembly: AssemblyTitle("拾词 · 任务栏背单词")]
[assembly: AssemblyDescription("在任务栏随手学一点英语")]
[assembly: AssemblyProduct("拾词 TinyLex")]
[assembly: AssemblyVersion("1.3.0.0")]

namespace TinyLex {
    internal static partial class Win {
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr w,int id,uint mods,uint vk);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr w,int id);
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr w,uint message,IntPtr wp,IntPtr lp);
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr w);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int RegisterWindowMessage(string s);
    }

    internal sealed class Signals:NativeWindow,IDisposable {
        internal const string Title="TinyLex.Taskbar.23DD45F5B1";
        internal const int Wake=0x8032;
        readonly int reloaded=Win.RegisterWindowMessage("TaskbarCreated");
        public Action Hotkey,Restore,Refresh;
        internal Signals() {
            var cp=new CreateParams { Caption=Title,Style=unchecked((int)0x80000000),ExStyle=0x80 };
            CreateHandle(cp);
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x312) {if(Hotkey!=null)Hotkey();return;}
            if(m.Msg==Wake) {if(Restore!=null)Restore();return;}
            if(m.Msg==reloaded||m.Msg==0x7E||m.Msg==0x1A||m.Msg==0x31A)
                if(Refresh!=null)Refresh();
            base.WndProc(ref m);
        }
        public void Dispose(){if(Handle!=IntPtr.Zero)DestroyHandle();}
    }

    internal sealed partial class Coach:ApplicationContext {
        readonly Signals hub=new Signals();
        readonly Timer timer=new Timer();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Deck data;
        BarSpot spot;
        Surface word,card;
        ContextMenuStrip menu;
        DisplayDialog display;
        Appearance View { get {return display==null?data.View:display.Value;} }
        bool hidden,over,light,paused,stopping,updating;
        long lastTick,elapsed,nextLayout,retryDock;
        int hotId=0;
        int misses=0;
        readonly string[] keys={"F8","F9","F10","Ctrl + Alt + H","Ctrl + Alt + F8"};
        readonly uint[] mods={0,0,0,3,3};
        readonly uint[] vks={0x77,0x78,0x79,0x48,0x77};
        string HotName {get{return hotId>0 ? keys[hotId-1]:"双击程序恢复";}}
        internal Coach(string folder,bool initiallyHidden=false) {
            data=new Deck(folder);
            hidden=initiallyHidden;
            hub.Hotkey=delegate{Toggle(!hidden);};
            hub.Restore=delegate{Toggle(false);};
            hub.Refresh=delegate{nextLayout=0;retryDock=0;};
            int requested=data.Key;
            if(!Bind(requested)) {
                foreach(int i in new[]{3,1,4,2,0})if(Bind(i))break;
            }
            timer.Interval=hidden?800:160;
            timer.Tick+=Tick;
            Layout(true);
            lastTick=clock.ElapsedMilliseconds;
            timer.Start();
#if CHECK
            RunChecks();
#else
            if(hotId==0) Alert("快捷键已被占用。可右键单词切换快捷键，隐藏后双击程序即可恢复。");
            else if(data.Key!=requested) Alert("原快捷键已被占用，已改用 "+HotName+" 隐藏和恢复。");
            if(data.Info!="")Alert(data.Info);
#endif
        }
        void Alert(string info){ MessageBox.Show(info,"拾词",MessageBoxButtons.OK,MessageBoxIcon.Information);}
        bool Bind(int idx) {
            if(idx+1==hotId)return true;
            if(!Win.RegisterHotKey(hub.Handle,idx+1,mods[idx]|0x4000,vks[idx]))return false;
            if(hotId!=0) Win.UnregisterHotKey(hub.Handle,hotId);
            data.Key=idx;hotId=idx+1; return true;
        }
        void Toggle(bool hide) {
            if(stopping)return;
            hidden=hide;
            if(menu!=null&&menu.Visible)menu.Close();
            if(hide && display!=null)display.DialogResult=DialogResult.Cancel;
            over=false;
            if(card!=null)card.Hide();
            if(word!=null)word.Hide();
            if(!hidden)Layout(true);
            timer.Interval=hidden?800:160;
            lastTick=clock.ElapsedMilliseconds;
        }
        void Layout(bool force) {
            if(hidden||updating||stopping)return;
            updating=true;nextLayout=clock.ElapsedMilliseconds+1800;
            try {
                BarSpot now=BarSpot.Locate(data.Floating||retryDock>clock.ElapsedMilliseconds,View.Width);
                bool theme=Win.Light();
                if(!now.Docked && (now.Offscreen||Win.FullScreen())) {
                    if(word!=null)word.Hide();
                    over=false;
                    if(card!=null)card.Hide();return;
                }
                if(word==null||!word.Alive||word.ParentHandle!=now.Parent||spot.Shell!=now.Shell
                    ||(now.Docked&&Win.GetParent(word.Handle)!=now.Parent)) {
                    if(word!=null)word.Dispose();
                    if(card!=null)card.Hide();
                    over=false;
                    word=new Surface(now.Parent,false);
                    word.Input=Mouse;force=true; misses=0;
                }
                if(spot.Box!=now.Box || light!=theme || !word.Visible || Win.Bounds(word.Handle)!=now.Box)force=true;
                spot=now;light=theme;
                if(force)Draw();
                if(spot.Docked&&word.Visible) {
                    Point c=new Point(now.Box.Left+now.Box.Width/2,now.Box.Top+now.Box.Height/2);
                    IntPtr hit=Win.WindowFromPoint(c);
                    // Only reorder our own child if a sibling in the same toolbar has come to the front.
                    if(hit!=word.Handle && Win.GetAncestor(hit,2)==now.Shell) {
                        word.Position(spot.Box);
                        if(Win.WindowFromPoint(c)!=word.Handle && ++misses>2) {
                            retryDock=clock.ElapsedMilliseconds+20000;nextLayout=0;
                        }
                    } else misses=0;
                }
            } catch (Exception ex) {
                Debug.WriteLine(ex);
                if(card!=null)card.Hide();
                if(word!=null)word.Hide();
                retryDock=clock.ElapsedMilliseconds+20000;nextLayout=clock.ElapsedMilliseconds+400;
            } finally {updating=false;}
        }
        void Draw() {
            if(hidden||stopping||word==null||!word.Alive)return;
            if(over&&!spot.Box.Contains(Cursor.Position))over=false;
            word.Paint(spot.Box,Art.Word(spot.Box.Size,spot.Scale,data.Now.En,spot.Docked,over,light,View.FontPixels));
            if(!over || paused) { if(card!=null)card.Hide(); return; }
            if(card==null||!card.Alive)card=new Surface(IntPtr.Zero,true);
            Bitmap image=Art.Card(spot.Scale,data.Now,data.Position+1,data.Words.Count,data.Starred,light,View.Scale);
            Rectangle wa=Screen.FromRectangle(spot.Box).WorkingArea;
            int x=Math.Max(wa.Left,Math.Min(spot.Box.Left+(spot.Box.Width-image.Width)/2,wa.Right-image.Width));
            int y=spot.Box.Top-image.Height;
            if(spot.Docked)y=Math.Min(y,wa.Bottom-image.Height);
            if(y<wa.Top)y=Math.Max(spot.Box.Bottom,wa.Top);
            card.Paint(new Rectangle(new Point(x,y),image.Size),image,View.Alpha);
        }
        void Mouse(int msg,int delta) {
            if(hidden||paused||display!=null||stopping||updating)return;
            if(msg==0x200) {
                if(!over && spot.Box.Contains(Cursor.Position)){over=true;timer.Interval=65;Draw();}
            } else if(msg==0x202) Step(1);
            else if(msg==0x20A && delta!=0)Step(delta>0?-1:1);
            else if(msg==0x208) Favorite();
            else if(msg==0x205) Menu();
        }
        void Step(int dir) {data.Move(dir);Changed();}
        void Changed() {elapsed=0;lastTick=clock.ElapsedMilliseconds;data.Save();Draw();}
        void Favorite(){data.Star();elapsed=0;Draw();}
        void Tick(object sender,EventArgs args) {
            long now=clock.ElapsedMilliseconds;
            long dt=now-lastTick;lastTick=now;
            if(hidden||paused||display!=null||stopping||updating)return;
            if(now>=nextLayout)Layout(false);
            if(word==null||!word.Visible)return;
            if(over) {
                var p=Cursor.Position;
                if(!spot.Box.Contains(p)||Win.WindowFromPoint(p)!=word.Handle) {
                    over=false;timer.Interval=160;Draw();
                    if(data.Delay>0)elapsed=Math.Min(elapsed,Math.Max(0,data.Delay*1000-3000));
                }
                return;
            }
            if(data.Delay==0||data.Words.Count<2)return;
            if(dt>0 && dt<2000)elapsed+=dt;
            if(elapsed>=1000L*data.Delay)Step(1);
        }
        protected override void ExitThreadCore() {
            if(stopping)return;
            stopping=true;
            timer.Stop();timer.Dispose();
            if(card!=null)card.Dispose();
            if(word!=null)word.Dispose();
            if(hotId>0)Win.UnregisterHotKey(hub.Handle,hotId);
            hub.Dispose(); data.Save(); base.ExitThreadCore();
        }
    }
    internal static class Program {
        [STAThread] static void Main(string[] args) {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool fresh;
            using(var mutex=new Mutex(true,@"Local\TinyLex_23DD45F5B1",out fresh)) {
                if(!fresh) {
                    var old=Win.FindWindow(null,Signals.Title);
                    if(old!=IntPtr.Zero)Win.PostMessage(old,Signals.Wake,IntPtr.Zero,IntPtr.Zero);
                    return;
                }
                try {
#if CHECK
                    string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-data");
#else
                    string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TinyLex");
#endif
                    using(var app=new Coach(folder,args.Contains("--hidden")))Application.Run(app);
                } finally {mutex.ReleaseMutex();}
            }
        }
    }
}
