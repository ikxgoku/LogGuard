using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;

namespace LogGuard {
    public sealed class CheckPoint {
        public string title,question,where,action,url;
        public bool weak;
        public bool Official {
            get {
                Uri u;
                return Uri.TryCreate(url, UriKind.Absolute,out u) && u.Scheme=="https" &&
                    u.UserInfo.Length==0 && u.IsDefaultPort &&
                    (u.Host=="myaccount.google.com" || u.Host=="mail.google.com");
            }
        }
    }
    public sealed class Service {
        public string name,hint;
        public CheckPoint[] checks;
        public static Service[] Catalog() {
            var serializer=new DataContractJsonSerializer(typeof(Service[]));
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("cuentas.json")){
                if(stream==null)throw new InvalidDataException("Falta la guía de cuentas.");
                return (Service[])serializer.ReadObject(stream);
            }
        }
    }
    internal enum Answer { Pending, Fine, Unsure, Problem }
    internal enum Signal { Pending, Fine, Check, Urgent }
    // No identifiers, credentials, tokens or financial data. Only local choices.
    internal sealed class AccountReview {
        internal readonly Service Provider;
        readonly Answer[] answers;
        internal int Position;
        public AccountReview(Service provider){
            Provider=provider;
            answers=new Answer[provider.checks.Length];
        }
        public int Count { get{return answers.Length;} }
        public int Completed { get{return answers.Count(v=>v!=Answer.Pending);} }
        public int Urgent { get{return Enumerable.Range(0,Count).Count(i=>Level(i)==Signal.Urgent);} }
        public int Unclear { get{return Enumerable.Range(0,Count).Count(i=>Level(i)==Signal.Check);} }
        public Signal Level(int i) {
            if(answers[i]==Answer.Fine)return Signal.Fine;
            if(answers[i]==Answer.Pending)return Signal.Pending;
            if(answers[i]==Answer.Unsure||Provider.checks[i].weak)return Signal.Check;
            return Signal.Urgent;
        }
        public Signal Overall {
            get {
                if(Urgent>0)return Signal.Urgent;
                if(Unclear>0)return Signal.Check;
                if(Completed==Count)return Signal.Fine;
                return Signal.Pending;
            }
        }
        public string Status {
            get {
                switch(Overall){
                    case Signal.Urgent:return "Alerta crítica";
                    case Signal.Check:return "Revisar";
                    case Signal.Fine:return "Sin alertas declaradas";
                    default:return Completed==0?"Sin revisar":"Revisión incompleta";
                }
            }
        }
        public string Guidance(int i){
            switch(Level(i)){
                case Signal.Urgent:return Provider.checks[i].action;
                case Signal.Check:return answers[i]==Answer.Problem?Provider.checks[i].action:
                    "Confirma los datos en la app oficial o con el soporte del proveedor. Si faltan datos, deja esta comprobación en revisión.";
                case Signal.Fine:return "Marcado según tu revisión. Si algo cambia, puedes corregir la respuesta.";
                default:return "Elige la opción que corresponda tras revisar el servicio. Si no puedes comprobarlo, marca Tengo dudas.";
            }
        }
        public void Mark(Answer a){answers[Position]=a;}
        public Answer Current {get{return answers[Position];}}
        public void Reset(){Array.Clear(answers,0,answers.Length);Position=0;}
        public int Priority(){
            foreach(var level in new[]{Signal.Urgent,Signal.Check,Signal.Pending})
                for(int i=0;i<Count;i++)if(Level(i)==level)return i;
            return 0;
        }
    }
}
