using System;
using System.ComponentModel;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

namespace LogGuard {
    internal static class SecurityLog {
        public const string Denied = "Windows no ha permitido leer el registro de Seguridad. Solicita acceso de lectura al responsable del equipo o abre un XML autorizado.";
        public static Review Scan(CancellationToken token){
            if(Environment.OSVersion.Platform!=PlatformID.Win32NT)
                throw new InvalidOperationException("La lectura de este equipo requiere Windows. Puedes probar un ejemplo o abrir un XML.");
            try { return ReadWindows(token); }
            catch(UnauthorizedAccessException){throw new InvalidOperationException(Denied);}
            catch(SecurityException){throw new InvalidOperationException(Denied);}
            catch(Win32Exception e){
                if(e.NativeErrorCode==5)throw new InvalidOperationException(Denied);
                throw;
            }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static Review ReadWindows(CancellationToken token){
            const string filter="*[System[(EventID=4624 or EventID=4625) and TimeCreated[timediff(@SystemTime) <= 86400000]]]";
            var q=new EventLogQuery("Security",PathType.LogName,filter){ReverseDirection=true};
            var result=new Review("Este equipo  ·  Últimas 24 horas");
            using(var reader=new EventLogReader(q)){
                while(true){
                    token.ThrowIfCancellationRequested();
                    using(var entry=reader.ReadEvent()){
                        if(entry==null)break;
                        if(result.Read>=Review.MaxRecords){result.Partial=true;break;}
                        using(var input=new StringReader(entry.ToXml()))
                        using(var xml=XmlReader.Create(input,Review.SafeXml()))
                            result.Add(XElement.Load(xml));
                    }
                }
            }
            token.ThrowIfCancellationRequested();
            return result.Finish();
        }
    }
}
