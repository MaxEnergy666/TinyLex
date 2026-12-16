using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

namespace TinyLex {
    internal sealed partial class Coach {
        // WinForms normally keeps the old submenu pressed until its hover timer expires.
        // Only close siblings on this level, so entering a child leaves its parent open.
        static void CloseSiblingMenu(ToolStripMenuItem current) {
            var owner=current.Owner;
            if(owner==null||!owner.Visible)return;
            foreach(ToolStripItem item in owner.Items) {
                var other=item as ToolStripDropDownItem;
                if(other==null||other==current||!other.HasDropDownItems||!other.DropDown.Visible)continue;
                other.HideDropDown();
                current.Select();
                other.Invalidate();
                current.Invalidate();
                owner.Update();
                break;
            }
        }
        static ToolStripMenuItem Add(ToolStripItemCollection group,string name,Action action,string hint="",bool check=false) {
            var mi=new ToolStripMenuItem(name);
            mi.Checked=check;mi.ShortcutKeyDisplayString=hint;
            mi.Padding=new Padding(2,4,2,4);
            mi.MouseEnter+=delegate{CloseSiblingMenu(mi);};
            if(action!=null)mi.Click+=delegate{action();};
            group.Add(mi); return mi;
        }
        internal static void BookChoices(ToolStripItemCollection target,Deck deck,Action changed) {
            foreach(int i in Deck.MenuOrder) {
                int k=i;
                if(k==3)target.Add(new ToolStripSeparator());
                var entry=Add(target,Deck.Names[k]+"   "+deck.Sets[k].Count.ToString("N0"),
                    delegate{deck.Set=k;changed();},"",k==deck.Set);
                entry.Enabled=deck.Sets[k].Count>0;
            }
        }
        void Menu() {
            if(paused||hidden)return;
            paused=true;over=false;Draw();
            if(menu!=null)menu.Dispose();
            menu=new ContextMenuStrip { ShowImageMargin=false,ShowCheckMargin=true,
                Font=new Font("Microsoft YaHei UI",9.25f,FontStyle.Regular,GraphicsUnit.Point),
                RenderMode=ToolStripRenderMode.System};
            menu.Closed+=delegate {paused=false;lastTick=clock.ElapsedMilliseconds;};
            var items=menu.Items;
            Add(items,"上一词",delegate{Step(-1);},"滚轮上");
            Add(items,"下一词",delegate{Step(1);},"左键");
            Add(items,data.Starred?"移出生词本":"加入生词本",Favorite,"中键");
            items.Add(new ToolStripSeparator());
            var books=Add(items,"词库 · "+Deck.Names[data.Set],null);
            BookChoices(books.DropDownItems,data,Changed);
            books.DropDownItems.Add(new ToolStripSeparator());
            Add(books.DropDownItems,"导入本地词表…",Import);
            Add(books.DropDownItems,"词库来源与说明…",ExamNotes);
            var schedule=Add(items,"换词 · "+(data.Delay==0?"手动":data.Delay+" 秒"),null);
            foreach(int n in Deck.Times) {
                int duration=n;
                Add(schedule.DropDownItems,n==0?"手动换词":n+" 秒",delegate{data.Delay=duration;Changed();},"",data.Delay==n);
            }
            Add(items,"显示设置…",ShowDisplay);
            var prefs=Add(items,"位置和快捷键",null);
            Add(prefs.DropDownItems,"自动嵌入任务栏",delegate{data.Floating=false;retryDock=0;Layout(true);data.Save();},"",!data.Floating);
            Add(prefs.DropDownItems,"浮在右下角",delegate{data.Floating=true;Layout(true);data.Save();},"",data.Floating);
            prefs.DropDownItems.Add(new ToolStripSeparator());
            for(int i=0;i<keys.Length;i++) {
                int k=i;
                Add(prefs.DropDownItems,keys[i],delegate{if(!Bind(k)) Alert("该快捷键已被其他程序占用，仍使用 "+HotName+"。");else data.Save();},"",hotId==k+1);
            }
            items.Add(new ToolStripSeparator());
            Add(items,"隐藏单词",delegate{Toggle(true);},HotName);
            Add(items,"退出拾词",delegate{ExitThread();});
            Win.SetForegroundWindow(hub.Handle);
            menu.Show(Cursor.Position,ToolStripDropDownDirection.AboveLeft);
        }
        void ExamNotes() {
            paused=true;
            try {
                using(var source=typeof(Deck).Assembly.GetManifestResourceStream("VOCAB-NOTICE.txt"))
                using(var rd=new StreamReader(source,System.Text.Encoding.UTF8))
                using(var box=new Form { Text="拾词 · 词库来源与说明",StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(680,480),MinimizeBox=false,ShowIcon=false })
                using(var info=new TextBox { Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=SystemColors.Window,BorderStyle=BorderStyle.None,Font=new Font("Microsoft YaHei UI",10) }) {
                    box.Padding=new Padding(18);
                    info.Text=rd.ReadToEnd().Replace("\r\n","\n").Replace("\n",Environment.NewLine);
                    info.Select(0,0);
                    box.Controls.Add(info);
                    box.ShowDialog();
                }
            } finally {paused=false;lastTick=clock.ElapsedMilliseconds;}
        }
        void Import() {
            paused=true;
            try {
                using(var dlg=new OpenFileDialog { Filter="词表 (*.txt, *.tsv, *.csv)|*.txt;*.tsv;*.csv|所有文件 (*.*)|*.*",Title="每行一个单词，英文与中文用逗号或制表符隔开",RestoreDirectory=true }) {
                    if(dlg.ShowDialog()!=DialogResult.OK)return;
                    var list=Deck.LoadText(dlg.FileName);
                    if(list.Count<1){Alert("未读到单词。每行请写一个单词和释义，如 clarify,澄清。");return;}
                    if(data.Sets[3].Count>0 && MessageBox.Show("已识别 "+list.Count+" 个单词。要用新词表替换“我的词库”吗？原文件和生词本会保留。","导入词表",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
                    if(data.UseCustom(list))Changed();
                    else Alert("无法保存词表，请检查本地文件夹是否可写。");
                }
            } catch(Exception ex){Alert("未能导入该文件。\r\n"+ex.Message);}
            finally {paused=false;lastTick=clock.ElapsedMilliseconds;}
        }
    }
}
