using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace TinyLex {
    internal sealed partial class Coach {
        void ShowDisplay() {
            if(display!=null||hidden||stopping)return;
            over=false;paused=true;
            if(card!=null)card.Hide();
            try {
                using(var dlg=new DisplayDialog(data,light)) {
                    display=dlg;
                    dlg.PreviewChange=delegate {
                        if(hidden||stopping)return;
                        int width=(int)Math.Round(View.Width*spot.Scale);
                        if(spot.Box.Width!=width||word==null||!word.Alive)Layout(true);
                        else Draw();
                    };
                    dlg.ShowDialog();
                }
            } finally {
                display=null;
                paused=false;
                lastTick=clock.ElapsedMilliseconds;
                Layout(true);
            }
        }
    }

    // The slider and its numeric editor have a single source of truth.
    internal sealed class SettingSlider : Control {
        readonly NumericUpDown editor;
        readonly float z;
        readonly Color accent=Art.Hex("087866");
        int AxisStart {get {return (int)Math.Round(10*z);}}
        int Span {get {return Math.Max(1,Width-2*AxisStart);}}
        public SettingSlider(NumericUpDown number,float scale) {
            editor=number;z=scale;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|
                ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
            AccessibleName=editor.AccessibleName;
            AccessibleRole=AccessibleRole.Slider;
            Cursor=Cursors.Hand; TabStop=true;
            editor.ValueChanged+=delegate {Invalidate();};
        }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float cx=AxisStart+Span*(float)((editor.Value-editor.Minimum)/(editor.Maximum-editor.Minimum)),cy=Height*.5f;
            using(var line=new Pen(Art.Hex("DDE6E5"),4*z)){
                line.StartCap=line.EndCap=LineCap.Round;
                g.DrawLine(line,AxisStart,cy,AxisStart+Span,cy);
                line.Color=accent;
                if(cx>AxisStart)g.DrawLine(line,AxisStart,cy,cx,cy);
            }
            float r=6.0f*z;
            if(Focused || Capture)using(var ring=new SolidBrush(Art.Hex("CAEDE4")))g.FillEllipse(ring,cx-9*z,cy-9*z,18*z,18*z);
            using(var brush=new SolidBrush(accent))g.FillEllipse(brush,cx-r,cy-r,2*r,2*r);
            g.FillEllipse(Brushes.White,cx-r*.54f,cy-r*.54f,r*1.08f,r*1.08f);
        }
        void Change(decimal val) {
            editor.Value=Math.Max(editor.Minimum,Math.Min(val,editor.Maximum));
        }
        void Slide(int x) {
            decimal t=(decimal)(x-AxisStart)/Span;
            decimal steps=Decimal.Round(t*(editor.Maximum-editor.Minimum)/editor.Increment,0,MidpointRounding.AwayFromZero);
            Change(editor.Minimum+steps*editor.Increment);
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left){Focus();Capture=true;Slide(e.X);Invalidate();}
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if(Capture&&(e.Button&MouseButtons.Left)!=0)Slide(e.X);
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            if(e.Button==MouseButtons.Left&&Capture){Slide(e.X);Capture=false;Invalidate();}
            base.OnMouseUp(e);
        }
        protected override void OnMouseWheel(MouseEventArgs e) {
            Change(editor.Value+Math.Sign(e.Delta)*editor.Increment);
        }
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override bool IsInputKey(Keys k) {
            Keys code=k&Keys.KeyCode;
            return (code>=Keys.Left&&code<=Keys.Down)||code==Keys.Home||code==Keys.End||base.IsInputKey(k);
        }
        protected override void OnKeyDown(KeyEventArgs e) {
            switch(e.KeyCode) {
                case Keys.Left: case Keys.Down: Change(editor.Value-editor.Increment);break;
                case Keys.Right: case Keys.Up: Change(editor.Value+editor.Increment);break;
                case Keys.Home:Change(editor.Minimum);break;
                case Keys.End:Change(editor.Maximum);break;
                default:base.OnKeyDown(e);return;
            }
            e.SuppressKeyPress=true;
        }
    }

    internal sealed class WordPreview : Control {
        readonly float z;
        readonly Entry entry;
        readonly int pos,total;
        readonly bool starred,light;
        internal Appearance Value;
        internal WordPreview(Deck deck,bool isLight,float scale) {
            z=scale;entry=deck.Now;pos=deck.Position+1;total=deck.Words.Count;
            starred=deck.Starred;light=isLight;Value=deck.View;
            SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
            AccessibleName="单词与悬浮卡片预览";AccessibleRole=AccessibleRole.Graphic;TabStop=false;
        }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            int h=(int)Math.Round(42*z),barY=Height-h;
            var state=g.Save();
            using(var mask=Art.Round(new RectangleF(.5f,.5f,Width-1,Height-1),11*z))g.SetClip(mask);
            // A quiet landscape gives the opacity preview a visible backdrop.
            var desk=new Rectangle(0,0,Width,barY);
            using(var sky=new LinearGradientBrush(desk,Art.Hex("ACCBD9"),Art.Hex("F6EBD4"),75f))g.FillRectangle(sky,desk);
            using(var sun=new SolidBrush(Color.FromArgb(193,255,249,220)))g.FillEllipse(sun,Width-92*z,25*z,46*z,46*z);
            Hill(g,barY,0.32f,0.67f,0.24f,Art.Hex("A0BFC0"));
            Hill(g,barY,0.71f,0.25f,0.69f,Art.Hex("769FA5"));
            Hill(g,barY,0.54f,0.91f,0.46f,Art.Hex("537F85"));
            using(var b=new SolidBrush(Art.Hex(light?"E8EDEE":"202831")))g.FillRectangle(b,0,barY,Width,h);
            using(var img=Art.Card(z,entry,pos,total,starred,light,Value.Scale))
            using(var attributes=new ImageAttributes()){
                var matrix=new ColorMatrix();matrix.Matrix33=Value.Alpha/255f;
                attributes.SetColorMatrix(matrix);
                var r=new Rectangle((Width-img.Width)/2,barY-img.Height-(int)(3*z),img.Width,img.Height);
                g.DrawImage(img,r,0,0,img.Width,img.Height,GraphicsUnit.Pixel,attributes);
            }
            var labelSize=new Size((int)Math.Round(Value.Width*z),(int)Math.Round(32*z));
            using(var word=Art.Word(labelSize,z,entry.En,true,true,light,Value.FontPixels))
                g.DrawImageUnscaled(word,(Width-word.Width)/2,barY+(h-word.Height)/2);
            g.Restore(state);
        }
        void Hill(Graphics g,int y,float left,float middle,float right,Color ink) {
            using(var hill=new GraphicsPath())using(var b=new SolidBrush(ink)){
                hill.AddBezier(0,left*y,Width*.26f,y*(left+.18f),Width*.3f,middle*y,Width*.52f,middle*y);
                hill.AddBezier(Width*.52f,middle*y,Width*.73f,middle*y,Width*.87f,right*y,Width,right*y);
                hill.AddLine(Width,y,0,y);hill.CloseFigure();g.FillPath(b,hill);
            }
        }
    }

    internal sealed class DisplayDialog:Form {
        readonly Deck deck;
        readonly float z;
        readonly WordPreview preview;
        readonly NumericUpDown fontSize,slotWidth,cardSize,transparency;
        readonly Color ink=Art.Hex("202F35"),secondary=Art.Hex("596971"),accent=Art.Hex("006F5E");
        readonly Timer previewTimer=new Timer {Interval=45};
        readonly Font titleFont,smallFont,numberFont,bodyFont;
        bool syncing;
        internal Action PreviewChange;
        internal Appearance Value {get;private set;}
        int P(int n){return (int)Math.Round(n*z);}
        Rectangle R(int x,int y,int w,int h){return new Rectangle(P(x),P(y),P(w),P(h));}
        internal DisplayDialog(Deck d,bool isLight){
            deck=d;Value=d.View;
            Rectangle work=Screen.PrimaryScreen.WorkingArea;
            int top=d.Now.Example.Length>57?330:298;
            int height=top+327;
            z=Math.Min(Win.Scale(Win.FindWindow("Shell_TrayWnd",null)),
                Math.Min((work.Height-60f)/height,(work.Width-24f)/532f));
            AutoScaleMode=AutoScaleMode.None;
            Text="拾词 · 显示设置";Name="DisplayDialog";
            FormBorderStyle=FormBorderStyle.FixedDialog;
            MinimizeBox=false;MaximizeBox=false;
            ShowInTaskbar=true;
            StartPosition=FormStartPosition.CenterScreen;
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor=Color.White;ForeColor=ink;
            bodyFont=new Font("Microsoft YaHei UI",13.4f*z,FontStyle.Regular,GraphicsUnit.Pixel);
            titleFont=new Font("Microsoft YaHei UI",15*z,FontStyle.Bold,GraphicsUnit.Pixel);
            smallFont=new Font("Microsoft YaHei UI",12.3f*z,FontStyle.Regular,GraphicsUnit.Pixel);
            numberFont=new Font("Segoe UI",14.4f*z,FontStyle.Regular,GraphicsUnit.Pixel);
            Font=bodyFont;ClientSize=new Size(P(532),P(height));
            SuspendLayout();
            preview=new WordPreview(deck,isLight,z){Bounds=R(20,17,492,top-31),BackColor=BackColor};
            Controls.Add(preview);
            Section("任务栏单词","长单词会自动缩小以适应宽度",top);
            fontSize=Row("单词字号",top+32,Appearance.MinFont/10m,Appearance.MaxFont/10m,.5m,"px");
            slotWidth=Row("占用宽度",top+73,Appearance.MinWidth,Appearance.MaxWidth,1m,"px");
            Line(top+119);
            Section("悬浮卡片","透明度为 0% 时，卡片完全不透明",top+133);
            cardSize=Row("卡片大小",top+165,Appearance.MinScale,Appearance.MaxScale,1m,"%");
            transparency=Row("透明度",top+206,0,Appearance.MaxTransparency,1m,"%");
            Line(top+257);
            var reset=MakeButton("恢复默认",20,top+274,100,false);
            var cancel=MakeButton("取消",328,top+274,84,false);
            var save=MakeButton("保存",424,top+274,88,true);
            reset.Click+=delegate{SetValues(Appearance.Defaults);};
            cancel.DialogResult=DialogResult.Cancel;
            CancelButton=cancel;AcceptButton=save;
            save.Click+=delegate{
                ReadEditors();
                var previous=deck.View;
                deck.View=Value;
                if(!deck.Save()){
                    deck.View=previous;
                    MessageBox.Show(this,"无法保存显示设置，请检查本地文件夹的写入权限。","拾词",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;
                }
                DialogResult=DialogResult.OK;
            };
            previewTimer.Tick+=delegate{
                previewTimer.Stop();
                if(!IsDisposed&&Visible&&PreviewChange!=null)PreviewChange();
            };
            SetValues(d.View);
            ResumeLayout(false);
        }
        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            if(!Win.IsWindowVisible(Handle))Win.ShowWindow(Handle,5);
            Activate();
        }
        void LabelAt(string text,int x,int y,int w,int h,Font font,Color color,ContentAlignment alignment) {
            Controls.Add(new Label {Text=text,Bounds=R(x,y,w,h),Font=font,ForeColor=color,
                TextAlign=alignment,UseMnemonic=false,AutoSize=false,Margin=Padding.Empty});
        }
        void Section(string title,string note,int y) {
            LabelAt(title,21,y,145,26,titleFont,ink,ContentAlignment.MiddleLeft);
            LabelAt(note,167,y,344,26,smallFont,secondary,ContentAlignment.MiddleRight);
        }
        void Line(int y) {
            Controls.Add(new Panel {Bounds=new Rectangle(P(22),P(y),P(488),1),BackColor=Art.Hex("E3E9E9")});
        }
        NumericUpDown Row(string label,int y,decimal min,decimal max,decimal step,string units) {
            LabelAt(label,22,y,80,34,bodyFont,ink,ContentAlignment.MiddleLeft);
            var edit=new NumericUpDown {
                AccessibleName=label,Font=numberFont,Minimum=min,Maximum=max,Increment=step,
                DecimalPlaces=step==.5m?1:0,TextAlign=HorizontalAlignment.Center,
                BackColor=Color.White,ForeColor=ink,BorderStyle=BorderStyle.FixedSingle,
                Width=P(75),Left=P(405)
            };
            edit.Top=P(y+17)-edit.Height/2;
            var slider=new SettingSlider(edit,z){ Bounds=R(106,y,281,34) };
            Controls.Add(slider);Controls.Add(edit);
            LabelAt(units,486,y,30,34,smallFont,secondary,ContentAlignment.MiddleLeft);
            edit.ValueChanged+=delegate { if(!syncing)ReadEditors(); };
            edit.Enter+=delegate {edit.Select(0,edit.Text.Length);};
            return edit;
        }
        Button MakeButton(string name,int x,int y,int width,bool primary) {
            var b=new Button {Text=name,Font=bodyFont,Bounds=R(x,y,width,35),FlatStyle=FlatStyle.Flat,
                BackColor=primary?accent:Art.Hex("F2F6F5"),ForeColor=primary?Color.White:ink,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderColor=primary?accent:Art.Hex("CFDAD9");
            b.FlatAppearance.MouseOverBackColor=primary?Art.Hex("075D50"):Art.Hex("EBF5F3");
            Controls.Add(b);return b;
        }
        void SetValues(Appearance view) {
            syncing=true;
            fontSize.Value=view.FontTenths/10m;slotWidth.Value=view.Width;
            cardSize.Value=view.Scale;transparency.Value=view.Transparency;
            syncing=false;ReadEditors();
        }
        void ReadEditors() {
            var v=new Appearance {
                FontTenths=(int)Math.Round(fontSize.Value*10m),Width=(int)Math.Round(slotWidth.Value),
                Scale=(int)Math.Round(cardSize.Value),Transparency=(int)Math.Round(transparency.Value)
            };
            if(v.FontTenths!=Value.FontTenths||v.Width!=Value.Width)previewTimer.Start();
            Value=v;preview.Value=v;preview.Invalidate();
        }
        protected override void Dispose(bool disposing) {
            if(disposing) {
                previewTimer.Dispose();PreviewChange=null;
                if(titleFont!=null)titleFont.Dispose();
                if(numberFont!=null)numberFont.Dispose();
                if(smallFont!=null)smallFont.Dispose();
                if(bodyFont!=null)bodyFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
