using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LogGuard {
    // Same visual frame, independent forms and state for each mode.
    internal abstract class ModeFrame:Form {
        protected const int W=956,H=668;
        protected float ScaleUI;
        int S(int n){return (int)Math.Round(n*ScaleUI);}
        float DX {get{return (ClientSize.Width-W*ScaleUI)/2;}}
        float DY {get{return (ClientSize.Height-H*ScaleUI)/2;}}
        protected ModeFrame(string title){
            Text="LogGuard  ·  "+title;BackColor=UI.Night;
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
            StartPosition=FormStartPosition.CenterScreen;ResizeRedraw=true;
            var work=Screen.PrimaryScreen.WorkingArea;
            using(var g=CreateGraphics())ScaleUI=Math.Min(Math.Max(g.DpiX/96,1),Math.Min((work.Width-28f)/W,(work.Height-60f)/H));
            ClientSize=new Size(S(W),S(H));
            MinimumSize=new Size(Math.Min(750,Width),Math.Min(560,Height));
            if(Environment.OSVersion.Platform==PlatformID.Win32NT)Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            KeyPreview=true;
        }
        protected ActionButton ButtonAt(string text,string icon,int x,int y,int w,Color bg,Action action,bool primary=false){
            var b=new ActionButton(text,icon,delegate{action();},primary);
            b.BackColor=bg;
            Action place=delegate{b.SetBounds((int)DX+S(x),(int)DY+S(y),S(w),S(primary?48:38));};
            place();Controls.Add(b);Resize+=delegate{place();};return b;
        }
        protected override void OnResize(EventArgs args){
            if(ClientSize.Width>0&&ClientSize.Height>0)ScaleUI=Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H);
            base.OnResize(args);
        }
        protected string Privacy="Tus datos se quedan en tu equipo.";
        protected abstract void Body(Graphics g);
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;UI.Prep(g);g.Clear(UI.Night);g.TranslateTransform(DX,DY);g.ScaleTransform(ScaleUI,ScaleUI);
            UI.Glyph(g,"shield",42,26,34,UI.Cyan);
            UI.Text(g,"LogGuard",84,22,155,43,26,UI.White,true);
            UI.Rule(g,42,83,872,UI.Edge);Body(g);
            UI.Rule(g,42,611,872,UI.Edge);
            UI.Glyph(g,"lock",42,631,17,UI.Green);
            UI.Text(g,Privacy,67,624,701,30,14,UI.Muted);
            UI.Text(g,"WINDOWS   /   0.2",655,624,259,30,13,UI.Muted,true,false,StringAlignment.Far);
        }
    }

    internal sealed class ModeMenu:ModeFrame {
        public ModeMenu():base("Elegir modo"){
            var left=ButtonAt("Abrir modo PC","pc",75,461,352,UI.Panel,()=>Choose(new Dashboard()),true);
            ButtonAt("Revisar mis cuentas","user",529,461,352,UI.Panel,()=>Choose(new AccountsWindow()),true);
            AcceptButton=left;
        }
        void Choose(Form f){
            var bounds=Bounds;
            Hide();
            try {
                using(f){f.StartPosition=FormStartPosition.Manual;f.Bounds=bounds;f.ShowDialog();}
            } finally {Show();Activate();}
        }
        protected override void Body(Graphics g){
            UI.Text(g,"Elige un modo",41,111,800,53,35,UI.White,true);
            UI.Text(g,"Cada revisión tiene sus propios datos y resultados.",42,166,844,33,18,UI.Muted);
            for(int i=0;i<2;i++){
                bool pc=i==0;int x=42+i*454;
                Color tint=pc?UI.Cyan:UI.Green;
                UI.Box(g,x,228,418,317,16,UI.Panel,UI.Edge);
                UI.Box(g,x+33,260,53,53,13,UI.Soft,Color.Transparent);
                UI.Glyph(g,pc?"pc":"user",x+44,271,31,tint);
                UI.Text(g,pc?"MODO PRINCIPAL":"REVISIÓN GUIADA",x+103,268,268,37,14,tint,true);
                UI.Text(g,pc?"Seguridad de mi PC":"Cuentas y accesos",x+31,330,359,39,25,UI.White,true);
                UI.Text(g,pc?"Analiza los inicios de sesión de Windows y busca posibles intentos de fuerza bruta en las últimas 24 horas.":
                    "Revisa sesiones, recuperación y permisos desde las apps oficiales de correo, banca y redes sociales.",x+31,369,356,78,16,UI.Muted,false,true);
            }
            UI.Text(g,"Puedes cambiar de modo al volver a este menú.",42,558,872,38,15,UI.Muted,false,false,StringAlignment.Center);
        }
    }

    internal sealed class AccountsWindow:ModeFrame {
        readonly AccountReview[] reviews;
        readonly ActionButton[] tabs,steps,choices;
        readonly ActionButton open,next,reset;
        int selected;
        bool summary;
        AccountReview Current {get{return reviews[selected];}}
        public AccountsWindow():base("Revisar mis cuentas"){
            Privacy="No introduzcas claves ni códigos. Al salir de este modo se borran tus respuestas.";
            reviews=Service.Catalog().Select(s=>new AccountReview(s)).ToArray();
            ButtonAt("Modos","prev",793,25,121,UI.Night,Close);
            tabs=new ActionButton[reviews.Length];
            for(int i=0;i<tabs.Length;i++){
                int n=i;
                tabs[i]=ButtonAt(reviews[i].Provider.name,"",42+220*i,98,212,UI.Night,()=>{selected=n;Go(Current.Position);});
            }
            steps=new ActionButton[reviews.Max(r=>r.Count)];
            for(int i=0;i<steps.Length;i++){
                int n=i;
                steps[i]=ButtonAt("","",39,251+45*i,256,UI.Night,()=>Go(n));
            }
            reset=ButtonAt("Nueva revisión","",39,542,256,UI.Night,delegate{
                if(MessageBox.Show(this,"¿Borrar las respuestas de este servicio para revisar otra cuenta?","Nueva revisión",
                    MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){Current.Reset();Go(0);}
            });
            open=ButtonAt("Abrir Google","",736,215,152,UI.Panel,Visit);
            choices=new ActionButton[3];
            for(int i=0;i<3;i++){
                int n=i+1;
                choices[i]=ButtonAt("","",342+i*185,394,177,UI.Panel,()=>{Current.Mark((Answer)n);RefreshView();});
            }
            next=ButtonAt("Siguiente","next",700,549,188,UI.Panel,delegate{
                if(summary)Go(Current.Priority());
                else if(Current.Position+1<Current.Count)Go(Current.Position+1);
                else {summary=true;RefreshView();}
            });
            summaryBtn=ButtonAt("Resumen","list",342,549,140,UI.Panel,delegate{summary=true;RefreshView();});
            addUndo=ButtonAt("Desmarcar","",490,549,128,UI.Panel,delegate{Current.Mark(Answer.Pending);RefreshView();});
            RefreshView();
        }
        readonly ActionButton addUndo,summaryBtn;
        void Visit(){
            var check=Current.Provider.checks[Current.Position];
            if(!check.Official)return;
            try{Process.Start(new ProcessStartInfo(check.url){UseShellExecute=true});}
            catch(Exception){MessageBox.Show(this,"Abre tu cuenta desde la app oficial de Google o Gmail.","No se abrió el navegador");}
        }
        void Go(int i){summary=false;Current.Position=i;RefreshView();}
        static Color Tone(Signal s){return s==Signal.Urgent?UI.Red:s==Signal.Check?UI.Gold:s==Signal.Fine?UI.Green:UI.Muted;}
        void RefreshView(){
            AccountReview r=Current;
            for(int i=0;i<tabs.Length;i++)tabs[i].Highlight=selected==i?(Color?)UI.Cyan:null;
            for(int i=0;i<steps.Length;i++){
                var b=steps[i]; b.Visible=i<r.Count;
                if(i>=r.Count)continue;
                b.Text=r.Provider.checks[i].title;
                var state=r.Level(i);
                b.Glyph=state==Signal.Pending?"":state==Signal.Fine?"ok":"alert";
                b.Highlight=state!=Signal.Pending?(Color?)Tone(state):!summary&&i==r.Position?(Color?)UI.Cyan:null;
                b.AccessibleName=b.Text+", "+new[]{"Pendiente","En orden","Revisar","Alerta crítica"}[(int)state];
            }
            reset.Enabled=r.Completed!=0;
            var item=r.Provider.checks[r.Position];
            open.Visible=!summary&&item.Official;
            open.Text=item.url!=null&&item.url.StartsWith("https://mail.")?"Abrir Gmail":"Abrir Google";
            string[] labels={"Todo en orden","Tengo dudas",item.weak?"Sin activar":"No lo reconozco"};
            for(int i=0;i<3;i++){
                choices[i].Visible=!summary;
                choices[i].Text=labels[i];
                choices[i].Highlight=(int)r.Current==i+1?(Color?)Tone(r.Level(r.Position)):null;
            }
            summaryBtn.Visible=!summary;
            addUndo.Visible=!summary&&r.Current!=Answer.Pending;
            next.Text=summary?"Ver prioridad":r.Position+1==r.Count?"Ver resumen":"Siguiente";
            next.Visible=!summary||r.Overall!=Signal.Fine;
            foreach(Control b in Controls)b.Invalidate();
            Invalidate();
        }
        protected override void Body(Graphics g){
            var r=Current;var s=r.Provider.checks[r.Position];
            UI.Text(g,"CUENTAS   /   REVISIÓN GUIADA",245,26,480,38,13,UI.Cyan,true);
            UI.Text(g,r.Provider.hint,41,140,873,53,15,UI.Muted,false,true);
            UI.Text(g,r.Status,40,191,265,31,19,Tone(r.Overall),true);
            UI.Text(g,r.Completed+" de "+r.Count+" comprobaciones",40,220,270,26,14,UI.Muted);
            UI.Box(g,315,198,599,400,15,UI.Panel,UI.Edge);
            if(summary){
                UI.Text(g,"Resumen de "+r.Provider.name,340,220,546,36,22,UI.White,true);
                int pending=r.Count-r.Completed;
                string counts=r.Urgent+(r.Urgent==1?" alerta crítica":" alertas críticas")+"   ·   "+r.Unclear+" por revisar   ·   "+pending+(pending==1?" pendiente":" pendientes");
                UI.Text(g,counts,342,263,540,27,16,UI.Muted);
                int i=r.Priority();
                bool clear=r.Overall==Signal.Fine;
                UI.Text(g,clear?"Revisión completada":"Prioridad  /  "+r.Provider.checks[i].title,341,321,542,32,18,Tone(r.Overall),true);
                UI.Text(g,clear?"Has marcado todas las comprobaciones en orden. Esto no garantiza que la cuenta esté protegida.":r.Level(i)==Signal.Pending?
                    "Abre esta comprobación y consulta el servicio. No se puede evaluar lo que sigue pendiente.":r.Guidance(i),341,353,540,106,16,UI.White,false,true);
                UI.Text(g,"Las alertas se basan en tus respuestas. LogGuard no ha leído ni modificado la cuenta.",341,465,540,64,15,UI.Muted,false,true);
            }else{
                UI.Text(g,"PASO "+(r.Position+1)+"   /   "+s.title.ToUpperInvariant(),341,218,390,33,13,UI.Cyan,true);
                UI.Text(g,s.question,340,255,551,46,19,UI.White,true,true);
                UI.Text(g,s.where,341,299,548,89,15,UI.Muted,false,true);
                UI.Text(g,new[]{"Tu revisión","En orden","Revisar","Alerta crítica"}[(int)r.Level(r.Position)],341,439,530,26,15,Tone(r.Level(r.Position)),true);
                UI.Text(g,r.Guidance(r.Position),341,465,549,75,15,UI.White,false,true);
            }

        }
    }
}
