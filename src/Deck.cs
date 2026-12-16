using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;

namespace TinyLex {
    // Stored as integer tenths of a logical pixel and whole percentages.
    internal struct Appearance {
        internal const int MinFont=90,MaxFont=220,MinWidth=80,MaxWidth=240;
        internal const int MinScale=60,MaxScale=135,MaxTransparency=90;
        internal const int DefaultFont=155,DefaultWidth=124,DefaultScale=92;
        internal int FontTenths,Width,Scale,Transparency;
        internal float FontPixels { get {return FontTenths/10f;} }
        internal byte Alpha { get {return (byte)((255*(100-Transparency)+50)/100);} }
        internal static Appearance Defaults {
            get {return new Appearance {FontTenths=DefaultFont,Width=DefaultWidth,Scale=DefaultScale};}
        }
    }

    internal sealed class Entry {
        public string En,Zh,Part,Example;
        public Entry(string en,string zh,string part,string example) {En=en; Zh=zh; Part=part; Example=example;}
    }

    internal sealed class Deck {
        // IDs 0–2 have been retired. Never reuse them for a new book's saved progress.
        internal const int Cet4=5, Cet6=6, Ielts=7, Tem8=8;
        internal static readonly string[] Names={"","","","我的词库","生词本","英语四级 CET-4","英语六级 CET-6","雅思 IELTS","英语专八 TEM-8"};
        internal static readonly int[] MenuOrder={Cet4,Cet6,Ielts,Tem8,3,4};
        internal readonly List<Entry>[] Sets=Names.Select(_=>new List<Entry>()).ToArray();
        internal readonly int[] Positions=new int[Names.Length];
        internal int Set=Cet4, Delay=45, Key;
        internal bool Floating;
        internal Appearance View=Appearance.Defaults;
        internal readonly string Folder;
        internal List<Entry> Words {get {return Sets[Set];}}
        internal int Position {get{return Positions[Set];}}
        internal Entry Now {get{return Words[Position];}}
        internal bool Starred {get {return Sets[4].Exists(x=>String.Equals(x.En,Now.En,StringComparison.OrdinalIgnoreCase));}}
        internal static readonly int[] Times={0,15,30,45,60,120,300};
        internal string Info="";
        internal Deck(string dir) {
            Folder=dir;
            ReadExam(Cet4,"cet4.gz");
            ReadExam(Cet6,"cet6.gz");
            ReadExam(Ielts,"ielts.gz");
            ReadExam(Tem8,"tem8.gz");
            try {
                Directory.CreateDirectory(Folder);
                ReadFile(3,"mywords.tsv"); ReadFile(4,"stars.tsv");
                string p=Path.Combine(Folder,"settings.txt");
                if(File.Exists(p))foreach(string row in File.ReadAllLines(p)) {
                    var a=row.Split('=');int k;
                    if(a.Length!=2||!Int32.TryParse(a[1],out k))continue;
                    switch(a[0]) {
                        case "list": if(k>=0&&k<Sets.Length&&Sets[k].Count>0)Set=k;break;
                        case "seconds": if(Times.Contains(k)) Delay=k;break;
                        case "hotkey": if(k>=0&&k<5)Key=k;break;
                        case "float": Floating=k==1;break;
                        case "wordSize10": if(k>=Appearance.MinFont&&k<=Appearance.MaxFont)View.FontTenths=k;break;
                        case "wordWidth": if(k>=Appearance.MinWidth&&k<=Appearance.MaxWidth)View.Width=k;break;
                        case "cardScale": if(k>=Appearance.MinScale&&k<=Appearance.MaxScale)View.Scale=k;break;
                        case "cardTransparency": if(k>=0&&k<=Appearance.MaxTransparency)View.Transparency=k;break;
                        default: foreach(int i in MenuOrder)
                            if(a[0]=="position"+i && k>=0&&k<Sets[i].Count)Positions[i]=k;
                            break;
                    }
                }
            } catch(IOException){Info="进度未能读取，本次将使用默认设置。";}
              catch(UnauthorizedAccessException){Info="本次无法保存进度。";}
        }
        void ReadExam(int index,string file) {
            using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
            using(var zip=new GZipStream(source,CompressionMode.Decompress))
            using(var reader=new StreamReader(zip,Encoding.UTF8)) {
                string line;
                while((line=reader.ReadLine())!=null) {
                    if(String.IsNullOrWhiteSpace(line))continue;
                    var a=line.Split('|');
                    if(a.Length!=4 || a[0].Length==0 || a[2].Length==0)
                        throw new InvalidDataException("Invalid entry in "+file);
                    Sets[index].Add(new Entry(a[0],a[2],a[1],a[3]));
                }
                if(Sets[index].Count==0)throw new InvalidDataException(file);
            }
        }
        void ReadFile(int index,string file) {
            string p=Path.Combine(Folder,file);
            if(!File.Exists(p))return;
            foreach(string line in File.ReadAllLines(p,Encoding.UTF8)) {
                string[] a=line.Split('\t');
                if(a.Length>=4&&a[0].Length>0&&a[1].Length>0)Sets[index].Add(new Entry(a[0],a[1],a[2],a[3]));
            }
        }
        bool Store(string name, IEnumerable<string> data) {
            try {
                Directory.CreateDirectory(Folder);
                string file=Path.Combine(Folder,name), tmp=file+".new";
                File.WriteAllLines(tmp,data, new UTF8Encoding(true));
                if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
                return true;
            } catch(IOException){} catch(UnauthorizedAccessException){}
            Info="当前文件夹无法写入，更改只能保留到退出。"; return false;
        }
        bool StoreSet(string path,List<Entry> entries) {
            return Store(path,entries.Select(e=>String.Join("\t",e.En,e.Zh,e.Part,e.Example)));
        }
        internal bool Save() {
            var data=new List<string>{"list="+Set,"seconds="+Delay,"hotkey="+Key,"float="+(Floating?1:0)};
            data.AddRange(new[]{"wordSize10="+View.FontTenths,"wordWidth="+View.Width,
                "cardScale="+View.Scale,"cardTransparency="+View.Transparency});
            foreach(int i in MenuOrder)data.Add("position"+i+"="+Positions[i]);
            return Store("settings.txt",data);
        }
        internal void Move(int dir) {Positions[Set]=(Position+dir+Words.Count)%Words.Count;}
        internal void Star() {
            Entry e=Now;
            var stars=Sets[4]; int idx=stars.FindIndex(x=>String.Equals(x.En,e.En,StringComparison.OrdinalIgnoreCase));
            if(idx>=0) {
                stars.RemoveAt(idx);
                if(Positions[4]>idx)Positions[4]--;
                if(Positions[4]>=stars.Count)Positions[4]=0;
                if(stars.Count==0&&Set==4)Set=Cet4;
            } else stars.Add(e);
            StoreSet("stars.tsv",stars);Save();
        }
        internal static List<Entry> Parse(string text) {
            var result=new List<Entry>();
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var re=new Regex(@"^\s*([a-zA-Z][a-zA-Z .'\-’]{0,69}?)\s*[\t,，|=]\s*(.+)$");
            var loose=new Regex(@"^\s*([a-zA-Z][a-zA-Z.'\-’]*)\s+(.+)$");
            using(var reader=new StringReader(text)) {
                string row;
                while((row=reader.ReadLine())!=null&&result.Count<50000) {
                    if(row.StartsWith("#")||row.Length>800)continue;
                    row=row.Trim().Trim('\uFEFF').Replace("\"\"","\"").Replace("\"","");
                    var m=re.Match(row);if(!m.Success)m=loose.Match(row);
                    if(!m.Success)continue;
                    var word=m.Groups[1].Value.Trim();
                    string[] more=m.Groups[2].Value.Trim().Split(new[]{'\t','|'},2);
                    string zh=more[0].Trim();
                    if(zh.Length==0 || (Regex.IsMatch(word,@"^(word|english)$",RegexOptions.IgnoreCase)&&Regex.IsMatch(zh,@"^(中文|释义|中文释义|meaning|translation)$",RegexOptions.IgnoreCase)))continue;
                    if(!seen.Add(word))continue;
                    result.Add(new Entry(word,zh,"",more.Length==2?more[1].Trim():""));
                }
            }
            return result;
        }
        internal static List<Entry> LoadText(string file) {
            if(new FileInfo(file).Length>10*1024*1024) throw new IOException("词表请控制在 10 MB 以内。");
            string text;
            try {text=File.ReadAllText(file,new UTF8Encoding(false,true));}
            catch(DecoderFallbackException){text=File.ReadAllText(file,Encoding.GetEncoding(54936));}
            return Parse(text);
        }
        internal bool UseCustom(List<Entry> list) {
            if(list.Count==0||!StoreSet("mywords.tsv",list))return false;
            Sets[3]=list; Set=3;Positions[3]=0;Save();return true;
        }
    }
}
