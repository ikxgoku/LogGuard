using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace LogGuard {
    public static class Reports {
        static string Describe(Finding a){
            return (a.High?"ALTO":"MEDIO")+" | "+a.First.User+" | "+a.First.Origin+" | "+a.First.Machine+
                Environment.NewLine+"Fallos: "+a.Failures.Count+" | Desde "+a.First.Time+" hasta "+a.Last.Time+
                Environment.NewLine+"Acceso posterior: "+(a.High?a.Success.Time:"sin acceso asociado")+
                Environment.NewLine+a.Advice;
        }
        public sealed class AlertRecord {
            public string riesgo,cuenta,origen,equipo,primero_utc,ultimo_utc,acceso_utc,recomendacion;
            public int fallos;
        }
        public sealed class Record {
            public string fuente,revision_utc,cobertura;
            public int leidos,excluidos,duplicados,analizados,fallos,accesos;
            public bool ejemplo,parcial;
            public AlertRecord[] alertas;
        }
        internal static void Write(Review report,string path) {
            var lines=new List<string>{
                "LogGuard | "+report.Source, "Revisión del "+report.Checked.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss")+" (hora local)",
                "Eventos analizados: "+report.Entries.Count,"Intentos fallidos: "+report.Failed,
                "Accesos correctos: "+(report.Entries.Count-report.Failed),"Alertas: "+report.Findings.Count,report.Coverage,
                "Regla: 5 fallos consecutivos en 5 minutos para la misma cuenta, origen y equipo.",
                "Riesgo alto si hay un acceso en los 5 minutos posteriores al último fallo.",
                "El resultado depende de la auditoría de Windows y de los registros disponibles.",
                "Una alerta no confirma una intrusión. Guarda este informe en privado.",""
            };
            if(report.Demo)lines.Insert(0,"EJEMPLO FICTICIO. Sin información de tu equipo.");
            foreach(var a in report.Findings){lines.Add(Describe(a));lines.Add("");}
            if(!String.Equals(Path.GetExtension(path),".json",StringComparison.OrdinalIgnoreCase)){
                File.WriteAllLines(path,lines,Encoding.UTF8);return;
            }
            var data=new Record{
                fuente=report.Source, ejemplo=report.Demo, revision_utc=report.Checked.ToString("o"),
                parcial=report.Partial, leidos=report.Read, excluidos=report.Skipped, duplicados=report.Duplicates,
                analizados=report.Entries.Count, fallos=report.Failed, accesos=report.Entries.Count-report.Failed,
                cobertura=report.Coverage, alertas=report.Findings.Select(a=>new AlertRecord{
                    riesgo=a.High?"alto":"medio",cuenta=a.First.User,origen=a.First.Origin,
                    equipo=a.First.Machine,fallos=a.Failures.Count,primero_utc=a.First.Utc.ToString("o"),
                    ultimo_utc=a.Last.Utc.ToString("o"),acceso_utc=a.High?a.Success.Utc.ToString("o"):null,
                    recomendacion=a.Advice}).ToArray()
            };
            var writer=new DataContractJsonSerializer(typeof(Record));
            using(var ms=new MemoryStream()){
                writer.WriteObject(ms,data);
                File.WriteAllBytes(path,ms.ToArray());
            }
        }
    }

    internal class EventList:Form{
        public EventList(Review review,float scale){
            Text=review.Demo?"LogGuard   /   Eventos ficticios":"LogGuard   /   Eventos de acceso";
            StartPosition=FormStartPosition.CenterParent;BackColor=UI.Night;ForeColor=UI.White;
            ClientSize=new Size((int)(925*scale),(int)(530*scale));MinimumSize=new Size(640,380);
            AutoScaleMode=AutoScaleMode.None;Font=UI.FontPx(Math.Max(13,15*scale));
            Padding=new Padding(18);
            var title=new Label{Text="Filtrar por IP, cuenta, equipo o resultado",Dock=DockStyle.Top,Height=35};
            var box=new TextBox{BackColor=UI.Soft,ForeColor=UI.White,BorderStyle=BorderStyle.FixedSingle,
                AccessibleName="Filtrar eventos",Dock=DockStyle.Top};
            var footer=new Label{Dock=DockStyle.Bottom,Height=36,ForeColor=UI.Muted,TextAlign=ContentAlignment.BottomLeft};
            var table=new DataGridView{Dock=DockStyle.Fill,VirtualMode=true,ReadOnly=true,AllowUserToAddRows=false,
                AllowUserToDeleteRows=false,AllowUserToResizeRows=false,BackgroundColor=UI.Panel,GridColor=UI.Edge,
                RowHeadersVisible=false,EnableHeadersVisualStyles=false,BorderStyle=BorderStyle.None,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
                CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,ColumnHeadersHeight=(int)(41*scale)};
            table.RowTemplate.Height=Math.Max(26,(int)(33*scale));
            table.DefaultCellStyle=new DataGridViewCellStyle{Font=this.Font,BackColor=UI.Panel,ForeColor=UI.White,
                SelectionBackColor=UI.C(0x20516A),SelectionForeColor=UI.White};
            table.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{Font=this.Font,BackColor=UI.Soft,ForeColor=UI.Cyan};
            string[] labels={"Hora local","Resultado","ID","Cuenta","Origen","Tipo","Equipo"};
            int[] weights={190,105,58,159,139,105,133};
            for(int i=0;i<labels.Length;i++){
                table.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=labels[i],FillWeight=weights[i],
                    SortMode=DataGridViewColumnSortMode.NotSortable,MinimumWidth=(int)(weights[i]*.76)});
            }
            var rows=review.Entries.AsEnumerable().Reverse().Select(e=>new[]{e.Time,e.Success?"Acceso":"Fallo",e.Id,
                e.User,e.Origin,e.Kind,e.Machine}).ToArray();
            string[][] visible=rows;
            table.CellValueNeeded+=(s,e)=>{if(e.RowIndex>=0&&e.RowIndex<visible.Length)e.Value=visible[e.RowIndex][e.ColumnIndex];};
            Action refresh=()=>{
                string val=box.Text.Trim();
                visible=val.Length==0?rows:rows.Where(r=>r.Any(c=>c.IndexOf(val,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
                table.RowCount=visible.Length;table.Invalidate();
                footer.Text=visible.Length+" de "+rows.Length+" eventos   ·   "+review.Source;
            };
            box.TextChanged+=delegate{refresh();};
            var pad=new Panel{Height=14,Dock=DockStyle.Top};
            Controls.AddRange(new Control[]{table,pad,box,title,footer});
            Shown+=delegate{refresh();box.Focus();};
            KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
        }
    }
}
