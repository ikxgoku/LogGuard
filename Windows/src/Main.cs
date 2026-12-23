using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

[assembly: AssemblyTitle("LogGuard")]
[assembly: AssemblyDescription("Análisis de Windows y revisión guiada de cuentas")]
[assembly: AssemblyProduct("LogGuard")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]

namespace LogGuard {
    static class Program {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [STAThread]
        public static void Main(){
            if(Environment.OSVersion.Platform==PlatformID.Win32NT)SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ModeMenu());
        }
    }
    sealed class Dashboard:Form {
        const int W=956,H=668;
        readonly ActionButton scan,example,xml,save,list,back,prev,next,cancel,modes;
        Review report;
        int page;
        string error;
        float scale=1;
        CancellationTokenSource active;
        bool working {get{return active!=null;}}
        public Dashboard(){
            Text="LogGuard  ·  Seguridad de Windows";BackColor=UI.Night;
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
            StartPosition=FormStartPosition.CenterScreen;ResizeRedraw=true;
            var work=Screen.PrimaryScreen.WorkingArea;
            using(var g=CreateGraphics()){
                scale=Math.Min(Math.Max(g.DpiX/96,1),Math.Min((work.Width-28f)/W,(work.Height-60f)/H));
            }
            ClientSize=new Size(S(W),S(H));
            MinimumSize=new Size(Math.Min(750,Width),Math.Min(560,Height));
            if(Environment.OSVersion.Platform==PlatformID.Win32NT)
                Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            scan=Add("Analizar mi PC","scan",delegate{Start(SecurityLog.Scan);},true);
            modes=Add("Modos","prev",delegate{Close();});
            example=Add("Ver ejemplo","",delegate{Display(Review.Example());});
            xml=Add("Abrir XML","file",OpenXml);
            save=Add("Guardar informe","save",Save);
            list=Add("Ver eventos","list",delegate{using(var form=new EventList(report,scale))form.ShowDialog(this);});
            back=Add("Inicio de PC","",delegate{Display(null);});
            prev=Add("","prev",delegate{if(page>0){page--;Arrange();}});
            next=Add("","next",delegate{if(page+1<report.Findings.Count){page++;Arrange();}});
            prev.AccessibleName="Alerta anterior";next.AccessibleName="Alerta siguiente";
            cancel=Add("Cancelar","",delegate{if(active!=null)active.Cancel();});
            Resize+=delegate {Arrange();};
            FormClosing+=delegate{if(active!=null)active.Cancel();};
            Arrange();
        }
        int S(float n){return (int)Math.Round(n*scale);}
        ActionButton Add(string text,string glyph,EventHandler act,bool primary=false){
            var b=new ActionButton(text,glyph,act,primary);Controls.Add(b);return b;
        }
        float DX {get{return (ClientSize.Width-W*scale)/2;}}
        float DY {get{return (ClientSize.Height-H*scale)/2;}}
        void Place(ActionButton b,int x,int y,int w,Color parent){
            b.BackColor=parent;
            b.SetBounds((int)DX+S(x),(int)DY+S(y),S(w),S(b.Primary?48:38));b.Visible=true;
        }
        void Arrange(){
            if(ClientSize.Width<=0||ClientSize.Height<=0)return;
            scale=Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H);
            SuspendLayout();
            foreach(Control b in Controls)b.Visible=false;
            if(working)Place(cancel,78,317,128,UI.Panel);
            else if(report==null){
                scan.Text="Analizar mi PC";
                Place(scan,78,317,204,UI.Panel);
                Place(modes,528,25,110,UI.Night);Place(example,648,25,126,UI.Night);Place(xml,784,25,130,UI.Night);
            }else{
                scan.Text=report.Demo?"Analizar mi PC":"Analizar de nuevo";
                Place(scan,692,105,222,UI.Night);
                Place(modes,638,25,110,UI.Night);
                Place(back,758,25,156,UI.Night);
                if(report.Entries.Count>0){
                    Place(list,42,551,153,UI.Night);
                    Place(save,205,551,186,UI.Night);
                }
                Place(xml,784,551,130,UI.Night);
                if(report.Findings.Count>1){
                    if(page>0)Place(prev,806,316,39,UI.Panel);
                    if(page<report.Findings.Count-1)Place(next,853,316,39,UI.Panel);
                }
            }
            ResumeLayout(false);Invalidate();
        }
        void Display(Review r){
            if(IsDisposed)return;
            error=null;report=r;page=0;Arrange();
        }
        async void Start(Func<CancellationToken,Review> read){
            if(working)return;
            active=new CancellationTokenSource();var token=active.Token;
            report=null;error=null;page=0;Arrange();
            try{
                var value=await Task.Run(()=>read(token));
                if(!token.IsCancellationRequested)report=value;
            }catch(OperationCanceledException){}
            catch(XmlException){error="No se pudo interpretar el XML. Usa una exportación de Seguridad de Windows.";}
            catch(Exception e){error=e.Message;}
            finally{
                active.Dispose();active=null;
                if(!IsDisposed)Arrange();
            }
        }
        void OpenXml(object sender,EventArgs args){
            using(var pick=new OpenFileDialog{Title="Abrir eventos de Seguridad",Filter="Eventos de Windows (*.xml)|*.xml"}){
                if(pick.ShowDialog(this)!=DialogResult.OK)return;
                var name=pick.FileName;
                Start(token=>{
                    using(var s=File.OpenRead(name)){
                        if(s.Length>64*1024*1024)throw new InvalidDataException("El XML supera 64 MB. Usa un intervalo más corto.");
                        return Review.FromXml(s,token);
                    }
                });
            }
        }
        void Save(object sender,EventArgs args){
            using(var dlg=new SaveFileDialog{Title="Guardar informe privado",Filter="Informe de texto (*.txt)|*.txt|Resumen JSON (*.json)|*.json",
              FileName="LogGuard-"+(report.Demo?"ejemplo-":"")+DateTime.Now.ToString("yyyyMMdd-HHmmss"),AddExtension=true,OverwritePrompt=true}){
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                try{
                    Reports.Write(report,dlg.FileName);
                    MessageBox.Show(this,"Informe guardado. Contiene información privada de las cuentas y los orígenes.","LogGuard");
                }catch(Exception e){MessageBox.Show(this,e.Message,"No se pudo guardar");}
            }
        }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;UI.Prep(g);g.Clear(UI.Night);g.TranslateTransform(DX,DY);g.ScaleTransform(scale,scale);
            UI.Glyph(g,"shield",42,26,34,UI.Cyan);
            UI.Text(g,"LogGuard",84,22,155,43,26,UI.White,true);
            UI.Text(g,"WINDOWS   /   0.2",245,26,205,38,12,UI.Muted,true);
            UI.Rule(g,42,83,872,UI.Edge);
            if(report==null)Welcome(g);else Summary(g);
            UI.Rule(g,42,611,872,UI.Edge);
            UI.Glyph(g,"lock",42,631,17,UI.Green);
            UI.Text(g,"Solo lectura   ·   Sin conexión",67,625,300,28,14,UI.Muted);
            UI.Text(g,report==null?"El análisis empieza cuando tú lo decides.":"Una alerta indica un patrón sospechoso. Verifica el acceso.",370,625,544,28,14,UI.Muted,false,false,StringAlignment.Far);
        }
        void Welcome(Graphics g){
            UI.Box(g,42,109,872,294,17,UI.Panel,UI.Edge);
            UI.Radar(g,758,257,0.99f);
            UI.Glyph(g,"clock",79,146,17,UI.Cyan);
            UI.Text(g,"ÚLTIMAS 24 HORAS",104,140,320,28,13,UI.Cyan,true);
            UI.Text(g,working?"Revisando los accesos…":error==null?"Revisa los accesos a tu PC":"No se pudo analizar",76,175,550,53,34,UI.White,true);
            string desc=working?"Leyendo los eventos de Seguridad de Windows. Puedes cancelar la revisión en cualquier momento.":
                error??"LogGuard busca posibles intentos de fuerza bruta en los inicios de sesión registrados por Windows.";
            UI.Text(g,desc,78,226,519,78,error==null?18:16,error==null?UI.Muted:UI.Gold,false,true);
            if(error==null&&!working)UI.Text(g,"Sin exportar archivos",300,317,263,48,15,UI.Muted);
            UI.Text(g,"¿Qué revisa LogGuard?",41,429,730,33,21,UI.White,true);
            string[] title={"Intentos fallidos","Accesos posteriores","Actividad por origen"};
            string[] sub={"5 fallos en 5 minutos para la misma cuenta y origen.","El riesgo sube si después se inicia sesión correctamente.","Consulta la hora, la cuenta y la IP que registró Windows."};
            string[] icon={"alert","ok","list"};
            for(int i=0;i<3;i++){
                int x=42+296*i;
                UI.Glyph(g,icon[i],x+2,483,20,new[]{UI.Gold,UI.Green,UI.Cyan}[i]);
                UI.Text(g,title[i],x+29,477,249,31,16,UI.White,true);
                UI.Text(g,sub[i],x,510,268,65,15,UI.Muted,false,true);
            }
        }
        void Summary(Graphics g){
            int count=report.Findings.Count;
            bool empty=report.Entries.Count==0;
            string header=empty?"Sin datos suficientes":count==0?"Sin alertas por esta regla":
                count==1?"Revisa 1 alerta":"Revisa "+count+" alertas";
            string source=report.Demo?"EJEMPLO FICTICIO   /   Estos datos no pertenecen a tu PC":
                report.Source+"   /   "+report.Checked.ToLocalTime().ToString("dd MMM yyyy, HH:mm");
            UI.Text(g,source,41,99,640,24,14,report.Demo?UI.Gold:UI.Cyan,true);
            UI.Text(g,header,40,123,630,45,31,UI.White,true);
            string[] labels={"Eventos analizados","Intentos fallidos","Accesos correctos","Alertas de riesgo alto"};
            int[] values={report.Entries.Count,report.Failed,report.Entries.Count-report.Failed,report.Findings.Count(f=>f.High)};
            Color[] colors={UI.Cyan,UI.Gold,UI.Green,UI.Red};
            for(int i=0;i<4;i++){
                int x=42+i*222;
                UI.Rule(g,x,186,206,colors[i],2.5f);
                UI.Text(g,empty?"—":values[i].ToString("N0"),x,195,205,41,30,UI.White,true);
                UI.Text(g,labels[i],x,233,206,26,15,UI.Muted);
            }
            UI.Text(g,report.Coverage,41,262,872,27,14,empty||report.Partial||report.Failed==0?UI.Gold:UI.Muted);
            UI.Box(g,42,304,872,225,13,UI.Panel,UI.Edge);
            if(count==0){
                UI.Glyph(g,empty?"alert":"list",72,339,31,empty?UI.Gold:UI.Cyan);
                UI.Text(g,empty?"Falta información":"No se alcanzó el umbral",118,334,725,39,23,UI.White,true);
                UI.Text(g,empty?"No hay suficientes registros compatibles. Comprueba si Windows registra los inicios de sesión y si dispones de permiso de lectura.":
                    "No se observaron cinco fallos en cinco minutos para una misma cuenta, origen y equipo. Esto no descarta otros tipos de acceso. Revisa los eventos si desconoces alguna sesión.",
                    72,377,805,104,17,UI.Muted,false,true);
                return;
            }
            var a=report.Findings[page];
            Color c=a.High?UI.Red:UI.Gold;
            UI.Text(g,a.High?"ALTO":"MEDIO",68,317,76,35,15,c,true);
            UI.Text(g,a.High?"Posible fuerza bruta seguida de un acceso":"Posible intento de fuerza bruta",145,316,527,38,19,UI.White,true);
            UI.Text(g,(page+1)+" de "+count,676,316,117,38,14,UI.Muted,false,false,StringAlignment.Far);
            UI.Text(g,a.First.Origin+"   ·   "+a.First.User+"   ·   "+a.Failures.Count+" fallos"+(a.High?" y un acceso correcto":""),68,357,810,29,16,UI.White);
            UI.Rule(g,78,408,798,UI.C(0x476483),2.5f);
            var duration=(a.End.Utc-a.First.Utc).TotalSeconds;
            int n=a.Failures.Count;
            for(int i=0;i<n;i+=Math.Max(1,n/100)){
                var position=duration>0?(a.Failures[i].Utc-a.First.Utc).TotalSeconds/duration:(double)i/(a.High?n:n-1);
                UI.Dot(g,78+798*(float)position,408,6,UI.Gold);
            }
            if(a.High)UI.Box(g,869,401,14,14,2,UI.Red,Color.Transparent);
            else UI.Dot(g,876,408,6,UI.Gold);
            UI.Text(g,a.First.Time+"   ·   Primer fallo",68,422,405,26,14,UI.Muted);
            UI.Text(g,a.End.Time+(a.High?"   ·   Acceso correcto":"   ·   Último fallo"),469,422,415,26,14,UI.Muted,false,false,StringAlignment.Far);
            UI.Text(g,a.Advice,68,454,813,57,16,UI.White,false,true);
        }
    }
}
