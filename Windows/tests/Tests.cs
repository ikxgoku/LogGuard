using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Xml;
using LogGuard;

class Tests {
    static int passed;
    static void Check(string label,bool ok){
        if(!ok)throw new Exception("Fallo: "+label);
        Console.WriteLine("OK  "+label);passed++;
    }
    static string Item(int t,bool ok=false,string ip="192.0.2.45",string user="alice",string kind="10",string host="PC"){
        string when=new DateTime(2026,1,2,1,0,0,DateTimeKind.Utc).AddSeconds(t).ToString("o",CultureInfo.InvariantCulture);
        return "<Event xmlns='http://schemas.microsoft.com/win/2004/08/events/event'><System>"+
            "<EventID>"+(ok?4624:4625)+"</EventID><TimeCreated SystemTime='"+when+"'/>"+
            "<EventRecordID>"+(t+1)+"</EventRecordID><Channel>Security</Channel><Computer>"+host+"</Computer></System>"+
            "<EventData><Data Name='TargetUserName'>"+user+"</Data><Data Name='TargetDomainName'>DOM</Data>"+
            "<Data Name='LogonType'>"+kind+"</Data><Data Name='IpAddress'>"+ip+"</Data></EventData></Event>";
    }
    static Review Read(params string[] rows){
        using(var ms=new MemoryStream(Encoding.UTF8.GetBytes("<Events>"+String.Concat(rows)+"</Events>")))
            return Review.FromXml(ms);
    }
    static void CheckAccounts(){
        var services=Service.Catalog();
        Check("Cuatro categorías independientes",services.Length==4 &&
              services.Select(s=>s.checks.Length).SequenceEqual(new[]{6,5,5,5}));
        Check("Guías completas",services.All(s=>s.checks.Count(c=>c.weak)==1 &&
              s.checks.All(c=>!String.IsNullOrWhiteSpace(c.where) &&
              !String.IsNullOrWhiteSpace(c.action) && !String.IsNullOrWhiteSpace(c.question))));
        Check("Solo enlaces oficiales de Google",services[0].checks.All(c=>c.Official) &&
              services.Skip(1).All(s=>s.checks.All(c=>c.url==null && !c.Official)));
        Check("Rechaza otro dominio, otro protocolo o credenciales en la URL",
              !new CheckPoint{url="https://mail.google.com.example.org/"}.Official &&
              !new CheckPoint{url="http://mail.google.com/"}.Official &&
              !new CheckPoint{url="https://nombre@mail.google.com/"}.Official);
        var account=new AccountReview(services[0]);
        var bank=new AccountReview(services[1]);
        Check("Empieza sin acceso a la cuenta",account.Status=="Sin revisar" && account.Completed==0);
        account.Mark(Answer.Fine);
        Check("No declara el resultado completo antes de tiempo",account.Status=="Revisión incompleta" && account.Priority()==1);
        account.Position=1;account.Mark(Answer.Unsure);
        Check("Duda de recuperación",account.Status=="Revisar" && account.Unclear==1);
        account.Position=2;account.Mark(Answer.Problem);
        Check("Reenvío ajeno tiene prioridad",account.Status=="Alerta crítica" && account.Urgent==1 &&
              account.Priority()==2 && account.Guidance(2)==services[0].checks[2].action);
        Check("Banca permanece sin revisar",bank.Completed==0 && bank.Overall==Signal.Pending);
        bank.Mark(Answer.Problem);
        account.Mark(Answer.Pending);
        Check("Desmarcar actualiza las prioridades",account.Overall==Signal.Check && account.Completed==2 &&
              account.Priority()==1 && account.Urgent==0);
        account.Reset();
        Check("Reiniciar solo afecta a la categoría elegida",account.Position==0 && account.Completed==0 &&
              bank.Overall==Signal.Urgent && bank.Completed==1);
        foreach(var s in services){
            var review=new AccountReview(s);
            for(int i=0;i<review.Count;i++){review.Position=i;review.Mark(Answer.Fine);}
            Check(s.name+" completa",review.Status=="Sin alertas declaradas" && review.Completed==review.Count);
            review.Position=Array.FindIndex(s.checks,c=>c.weak);
            review.Mark(Answer.Problem);
            Check(s.name+" sin segundo factor requiere revisión",review.Overall==Signal.Check &&
                  review.Guidance(review.Position)==s.checks[review.Position].action && review.Urgent==0);
        }
    }
    public static void Main(){
        string four=Item(0)+Item(60)+Item(120)+Item(240);
        string five=four+Item(300);
        Check("Cuatro fallos",Read(four).Findings.Count==0);
        Check("Umbral inclusivo en 300 s",Read(five).Findings.Single().High==false);
        Check("Fuera de la ventana",Read(four,Item(301)).Findings.Count==0);
        Check("Ventana deslizante",Read(four,Item(301),Item(333)).Findings.Single().First.Number==61);
        Check("Orden inverso y éxito a los 300 s",Read(Item(600,true),five).Findings.Single().High);
        Check("Éxito tardío",!Read(five,Item(601,true)).Findings.Single().High);
        Check("Otra cuenta",!Read(five,Item(350,true,user:"other")).Findings.Single().High);
        Check("Otro equipo",Read(four,Item(300,host:"OTRO")).Findings.Count==0);
        Check("Otro origen",Read(four,Item(300,ip:"192.0.2.66")).Findings.Count==0);
        Check("IPv4 en IPv6 y usuario con mayúsculas",Read(five,Item(305,true,ip:"::ffff:192.0.2.45",user:"ALICE")).Findings.Single().High);
        Check("Se reinicia tras éxito",Read(four,Item(250,true),Item(300)).Findings.Count==0);
        Check("Duplicados",Read(four,Item(60)).Duplicates==1 && Read(four,Item(60)).Findings.Count==0);
        Check("Una alerta por episodio",Read(five,Item(320),Item(340),Item(641,true)).Findings.Single().Failures.Count==7);
        Check("Dos episodios",Read(five,Item(800),Item(810),Item(820),Item(830),Item(840)).Findings.Count==2);
        Check("Servicio omitido",Read(Item(1,kind:"5")).Skipped==1);
        Check("Origen remoto ausente",Read(Item(1,ip:"-")).Skipped==1);
        Check("Cuenta local sin IP",Read(Item(1,ip:"-",kind:"2")).Entries.Single().Origin.StartsWith("Local"));
        Check("Sin eventos",Read().Coverage.Contains("Sin eventos"));
        Check("Archivo UTF-16",Review.FromXml(new MemoryStream(Encoding.Unicode.GetPreamble().Concat(
            Encoding.Unicode.GetBytes("<Events>"+five+"</Events>")).ToArray())).Findings.Count==1);
        bool blocked=false;
        try{Review.FromXml(new MemoryStream(Encoding.UTF8.GetBytes("<!DOCTYPE Events><Events/>")));}
        catch(XmlException){blocked=true;}
        Check("XML sin DTD",blocked);
        bool canceled=false;
        try{Review.FromXml(new MemoryStream(Encoding.UTF8.GetBytes("<Events/>")),new CancellationToken(true));}
        catch(OperationCanceledException){canceled=true;}
        Check("Cancelar",canceled);
        var demo=Review.Example();
        Check("19 eventos, 2 alertas",demo.Entries.Count==19 && demo.Failed==11 && demo.Findings.Count==2 && demo.Findings.First().High&&!demo.Findings.Last().High);
        string name=Path.Combine(Path.GetTempPath(),"lg-"+Guid.NewGuid().ToString("N"));
        try {
            Reports.Write(demo,name+".txt");
            Check("Texto",File.ReadAllText(name+".txt").Contains("EJEMPLO FICTICIO"));
            Reports.Write(demo,name+".json");
            string json=File.ReadAllText(name+".json");
            Check("JSON",json.Contains("\"alertas\":[{") && json.Contains("\"riesgo\":\"alto\"") && json.Contains("\"riesgo\":\"medio\""));
            Reports.Write(Read(Item(1)),name+".json");
            Check("JSON sin alertas",File.ReadAllText(name+".json").Contains("\"alertas\":[]"));
        } finally {
            File.Delete(name+".txt");File.Delete(name+".json");
        }
        CheckAccounts();
        Console.WriteLine("Pruebas superadas: "+passed);
    }
}
