using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Text.RegularExpressions;
namespace TinyLex {
    internal static class Test13 {
        static void Ok(bool x,string why){if(!x)throw new Exception(why);}
        static string path;
        static readonly int[] order={5,6,7,8,3,4};
        static void CheckMenu(Deck d,int option){
            bool called=false;
            using(var m=new ContextMenuStrip()){
                Coach.BookChoices(m.Items,d,delegate{called=true;});
                var items=m.Items.OfType<ToolStripMenuItem>().ToArray();
                Ok(items.Length==6&&m.Items.Count==7&&m.Items[4] is ToolStripSeparator,"separator");
                for(int i=0;i<6;i++){
                    int idx=order[i];
                    Ok(items[i].Text==Deck.Names[idx]+"   "+d.Sets[idx].Count.ToString("N0"),"caption");
                    Ok(items[i].Checked==(idx==d.Set)&&items[i].Enabled==(d.Sets[idx].Count>0),"choice state");
                }
                items[Array.IndexOf(order,option)].PerformClick();
                Ok(called&&d.Set==option,"click");
            }
        }
        static void Settings(int oldId){
            File.WriteAllText(Path.Combine(path,"settings.txt"),"list="+oldId+"\nposition0=19\nposition1=55\nposition2=56\nposition3=1\nposition4=0\nposition5=239\nposition6=201\nseconds=45\nhotkey=2\nfloat=1\nwordSize10=145\nwordWidth=80\ncardScale=82\ncardTransparency=8\n");
            var d=new Deck(path);
            Ok(d.Set==(oldId==5||oldId==6?oldId:5),"legacy default");
            Ok(d.View.FontTenths==145&&d.View.Width==80&&d.View.Scale==82&&d.View.Transparency==8&&d.Floating&&d.Key==2&&d.Delay==45,"old settings");
            Ok(d.Positions[5]==239&&d.Positions[6]==201&&d.Positions[7]==0&&d.Positions[8]==0&&d.Positions.Take(3).Sum()==0,"saved positions");
            Ok(d.Save()&&!Regex.IsMatch(File.ReadAllText(Path.Combine(path,"settings.txt")),"position[012]="),"drop obsolete IDs");
        }
        [STAThread]static void Main(string[] args){
            Application.EnableVisualStyles();
            path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-"+Guid.NewGuid().ToString("N"));
            var d=new Deck(path);
            Ok(d.Set==5&&Deck.MenuOrder.SequenceEqual(order),"default");
            Ok(d.Sets.Select(x=>x.Count).SequenceEqual(new[]{0,0,0,0,0,4543,3991,5274,12410}),"counts");
            var res=Assembly.GetExecutingAssembly().GetManifestResourceNames();
            Ok(!res.Contains("words.txt")&&res.Contains("VOCAB-NOTICE.txt"),"retired resource");
            foreach(int i in new[]{0,1,2,3,4,5,6,99,-1})Settings(i);
            d=new Deck(path);
            CheckMenu(d,7);
            Ok(d.Now.En=="sustainable","ielts");
            d.Move(-1);Ok(d.Position==5273,"wrap");
            d.Move(1);Ok(d.Position==0,"next");d.Move(1);d.Star();
            var saved=d.Now.En;
            CheckMenu(d,8);Ok(d.Now.En=="meticulous","tem8");
            d.Move(-1);Ok(d.Position==12409&&d.Save(),"last");
            var d2=new Deck(path);
            Ok(d2.Set==8&&d2.Position==12409&&d2.Positions[7]==1&&d2.Positions[5]==239&&d2.Positions[6]==201,"position retention");
            CheckMenu(d2,4);Ok(d2.Now.En==saved&&d2.Starred,"favorite retention");d2.Star();
            Ok(d2.Set==5&&d2.Position==239&&d2.Words.Count==4543,"last favorite");
            Ok(d2.UseCustom(Deck.Parse("explain,说明\nread,阅读\n")),"import");d2.Move(1);d2.Save();
            var d3=new Deck(path);Ok(d3.Set==3&&d3.Now.En=="read","import active");
            d3.Sets[4].Add(new Entry("legacy","旧收藏","n.","a lasting legacy"));
            CheckMenu(d3,6);Ok(d3.Set==6&&d3.Position==201,"cet6");
            File.WriteAllText(Path.Combine(path,"stars.tsv"),"legacy\t旧收藏\tn.\ta lasting legacy\r\n",Encoding.UTF8);
            File.WriteAllText(Path.Combine(path,"settings.txt"),"list=4\nposition3=1\nposition4=0\n",Encoding.UTF8);
            var d4=new Deck(path);Ok(d4.Set==4&&d4.Now.Zh=="旧收藏"&&d4.Sets[3][1].En=="read","old favorites");
            Console.WriteLine("PASS menu, switching, progress, migration, removed IDs, favorites, import, display");
            var zh=new Regex("[\u4e00-\u9fff]");
            foreach(int id in order.Take(4)){
                var list=d.Sets[id];
                Ok(list.Select(t=>t.En).Distinct(StringComparer.OrdinalIgnoreCase).Count()==list.Count,"duplicates");
                Ok(list.All(e=>e.En.Length>0&&e.Part.Length>0&&zh.IsMatch(e.Zh)),"missing gloss");
                if(args.Contains("complete"))Ok(list.All(e=>!String.IsNullOrWhiteSpace(e.Example)),"missing example");
                int rendered=0;
                if(id>=7){
                    var longest=list.OrderByDescending(t=>t.En.Length).First();
                    for(int i=0;i<list.Count;i++){
                        var e=list[i];
                        if(!args.Contains("render")&&i!=0&&i!=list.Count-1&&e!=longest)continue;
                        using(var label=Art.Word(new Size(100,40),1.25f,e.En,true,true,false,14.5f))
                        using(var card=Art.Card(1.25f,e,i+1,list.Count,true,false,82)){
                            Ok(label.Width==100&&card.Width>=328&&card.Height>95,"card bounds");
                            if(i==0||i==list.Count-1||e==longest)card.Save(Path.Combine(path,id+"-"+i+".png"),System.Drawing.Imaging.ImageFormat.Png);
                            rendered++;
                        }
                    }
                }
                Console.WriteLine("PASS book {0} entries {1} rendered {2} with examples {3}",id,list.Count,rendered,list.Count(t=>t.Example.Length>0));
            }
            Console.WriteLine(path);
        }
    }
}
