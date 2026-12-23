using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Xml;
using System.Xml.Linq;

namespace LogGuard {
    internal sealed class Entry {
        public DateTime Utc;
        public long Number;
        public string Machine, User, Origin, Kind;
        public bool Success;
        public string Time { get { return Utc.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss"); } }
        public string Id { get { return Success ? "4624" : "4625"; } }
    }

    internal sealed class Finding {
        public readonly List<Entry> Failures = new List<Entry>();
        public Entry Success;
        public Entry First { get { return Failures[0]; } }
        public Entry Last { get { return Failures[Failures.Count-1]; } }
        public Entry End { get { return Success ?? Last; } }
        public bool High { get { return Success != null; } }
        public string Advice {
            get {
                return High
                    ? "Si desconoces el acceso, revisa las sesiones y cambia la contraseña desde un dispositivo de confianza."
                    : "Comprueba si hubo errores al escribir la contraseña o si una aplicación usa una clave antigua.";
            }
        }
    }

    internal static class Detector {
        static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
        public static List<Finding> Analyze(List<Entry> ordered) {
            var results = new List<Finding>();
            var groups = ordered.GroupBy(e => new {
                Host=e.Machine.ToUpperInvariant(), User=e.User.ToUpperInvariant(), e.Origin
            });
            foreach (var group in groups) {
                var recent = new Queue<Entry>();
                Finding open = null;
                foreach (Entry e in group) {
                    if (open != null && e.Utc - open.Last.Utc > Window) open = null;
                    if (e.Success) {
                        if (open != null) open.Success = e;
                        open = null;
                        recent.Clear();
                    } else if (open != null) {
                        open.Failures.Add(e);
                    } else {
                        while (recent.Count > 0 && e.Utc - recent.Peek().Utc > Window)
                            recent.Dequeue();
                        recent.Enqueue(e);
                        if (recent.Count == 5) {
                            open = new Finding();
                            open.Failures.AddRange(recent);
                            results.Add(open);
                            recent.Clear();
                        }
                    }
                }
            }
            return results.OrderByDescending(a=>a.High).ThenByDescending(a=>a.End.Utc).ToList();
        }
    }

    internal sealed class Review {
        public const int MaxRecords = 50000;
        public string Source;
        public bool Demo, Partial;
        public int Read, Skipped, Duplicates, Failed;
        public DateTime Checked = DateTime.UtcNow;
        public List<Entry> Entries = new List<Entry>();
        public List<Finding> Findings = new List<Finding>();
        readonly HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public Review(string source) { Source=source; }
        public void Add(XElement item) {
            Read++;
            Entry e=Parse(item);
            if(e==null){ Skipped++; return; }
            if(e.Number>0 && !seen.Add(e.Machine+"|"+e.Number+"|"+e.Utc.Ticks)){
                Duplicates++; return;
            }
            Entries.Add(e);
        }
        public Review Finish() {
            Entries=Entries.OrderBy(e=>e.Utc).ThenBy(e=>e.Number).ToList();
            Failed=Entries.Count(e=>!e.Success);
            Findings=Detector.Analyze(Entries);
            return this;
        }
        public string Coverage {
            get {
                if(Entries.Count==0) return Read==0 ? "Sin eventos disponibles. No se puede evaluar el riesgo."
                    : "Ningún evento compatible. Los datos no permiten evaluar el riesgo.";
                string text = Partial ? "Revisión parcial. Límite de 50 000 registros. " : "";
                if(Failed==0) text+="Sin fallos visibles. Comprueba la auditoría de errores. ";
                text+=Read.ToString("N0")+" leídos  ·  "+Skipped+" excluidos  ·  "+Duplicates+" duplicados";
                return text;
            }
        }

        static string Field(XElement x, string name) {
            var node=x.Element(x.Name.Namespace+name);
            return node==null ? "" : node.Value.Trim();
        }
        static readonly Dictionary<string,string> types=new Dictionary<string,string>{
            {"2","Interactivo"},{"3","Red"},{"7","Desbloqueo"},{"8","Red"},
            {"10","Remoto"},{"11","Interactivo en caché"},{"12","Remoto en caché"},{"13","Desbloqueo en caché"}};
        static string Clean(string text) {
            return new string(text.Where(c=>!Char.IsControl(c) &&
                Char.GetUnicodeCategory(c)!=UnicodeCategory.Format).ToArray()).Trim();
        }
        static Entry Parse(XElement item) {
            XNamespace ns=item.Name.Namespace;
            var sys=item.Element(ns+"System");
            var data=item.Element(ns+"EventData");
            if(sys==null || data==null || Field(sys,"Channel")!="Security") return null;
            string id=Field(sys,"EventID");
            if(id!="4624" && id!="4625") return null;
            XElement stamp=sys.Element(ns+"TimeCreated");
            DateTimeOffset when;
            if(stamp==null || !DateTimeOffset.TryParse((string)stamp.Attribute("SystemTime"),
                CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out when))
                return null;
            var fields = new Dictionary<string,string>();
            foreach(var d in data.Elements(ns+"Data")) fields[(string)d.Attribute("Name") ?? ""]=d.Value.Trim();
            string type,kind,user,domain,raw;
            if(!fields.TryGetValue("LogonType",out type)||!types.TryGetValue(type,out kind)||
                !fields.TryGetValue("TargetUserName",out user))return null;
            user=Clean(user);
            string host=Clean(Field(sys,"Computer"));
            if(user==""||user=="-"||host=="")return null;
            if(fields.TryGetValue("TargetDomainName",out domain)&&domain!=""&&domain!="-")
                user=Clean(domain)+"\\"+user;
            fields.TryGetValue("IpAddress",out raw);
            string origin;
            IPAddress ip;
            if(IPAddress.TryParse(raw??"",out ip)) {
                if(ip.IsIPv4MappedToIPv6) ip=ip.MapToIPv4();
                if(ip.Equals(IPAddress.Any)||ip.Equals(IPAddress.IPv6Any))return null;
                origin=ip.ToString();
            } else if((String.IsNullOrEmpty(raw)||raw=="-")&&
                      (type=="2"||type=="7"||type=="11"||type=="13")) origin="Local (sin IP)";
            else return null;
            long number;
            Int64.TryParse(Field(sys,"EventRecordID"),out number);
            return new Entry{Utc=when.UtcDateTime,Number=number,User=user,Machine=host,
                Origin=origin,Kind=kind,Success=id=="4624"};
        }
        public static XmlReaderSettings SafeXml() {
            return new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,
                MaxCharactersInDocument=64*1024*1024,IgnoreComments=true };
        }
        public static Review FromXml(Stream file,System.Threading.CancellationToken token=default(System.Threading.CancellationToken)) {
            var r=new Review("Archivo XML");
            using(var xml=XmlReader.Create(file,SafeXml())){
                while(!xml.EOF) {
                    token.ThrowIfCancellationRequested();
                    if(xml.NodeType==XmlNodeType.Element&&xml.LocalName=="Event"){
                        if(r.Read>=MaxRecords){r.Partial=true;break;}
                        r.Add((XElement)XNode.ReadFrom(xml));
                    } else xml.Read();
                }
            }
            return r.Finish();
        }
        public static Review Example() {
            var r=new Review("Ejemplo ficticio"){Demo=true};
            var start=new DateTime(2026,7,15,10,0,0,DateTimeKind.Local).ToUniversalTime();
            Action<int,string,string,bool> add=(sec,ip,user,ok)=>{
                r.Read++;
                r.Entries.Add(new Entry {Utc=start.AddSeconds(sec),Number=r.Read,Machine="EQUIPO-DEMO",
                    Origin=ip,User=user,Success=ok,Kind="Remoto"});
            };
            add(-7200,"192.0.2.10","ana",true);
            add(-6300,"192.0.2.20","carlos",false);
            add(-6270,"192.0.2.20","carlos",true);
            add(-1800,"192.0.2.30","maria",true);
            foreach(int n in new[]{1,25,72,150,225,250}) add(n,"192.0.2.15","demo",n==250);
            foreach(int n in new[]{0,60,120,180,300}) add(3600+n,"198.51.100.8","luz",false);
            foreach(int n in new[]{15,315}) add(3600+n,"198.51.100.8","omar",true);
            foreach(int n in new[]{210,330}) add(3600+n,"198.51.100.9","luz",true);
            return r.Finish();
        }
    }
}
