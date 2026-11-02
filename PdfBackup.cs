using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using System.Xml.Serialization;

namespace DonCamillo {
internal static class PdfBackup {
 static readonly Encoding Latin=Encoding.GetEncoding(1252);
 static string Escape(string text){return text.Replace("\\","\\\\").Replace("(","\\(").Replace(")","\\)").Replace("\r"," ").Replace("\n"," ");}
 static IEnumerable<string> Lines(Ledger book){
   yield return "Personalbericht  |  "+DateTime.Now.ToString("dd.MM.yyyy HH:mm");
   foreach(var p in book.People.OrderBy(x=>x.Name)){
     yield return "";yield return p.Name+"  |  "+p.Role;
     yield return "Jahresurlaub: "+p.Days+" Tage   Anfangsguthaben: "+p.Opening+" min";
     foreach(var r in p.Rates.OrderBy(x=>x.From))yield return "Stundenlohn ab "+r.From.ToString("MM.yyyy")+": "+r.Wage.ToString("C");
     foreach(var m in book.Models.Where(x=>x.Person==p.Id))yield return "Modell: "+m.Name+"   "+m.Wage.ToString("C")+"/h   Budget "+m.Budget.ToString("C");
     foreach(var s in book.Shifts.Where(x=>x.Person==p.Id).OrderBy(x=>x.Start))yield return s.Start.ToString("dd.MM.yyyy HH:mm")+" bis "+s.End.ToString("dd.MM.yyyy HH:mm")+"   Pause "+s.Pause+" min   Netto "+s.Minutes+" min";
     foreach(var l in book.Leaves.Where(x=>x.Person==p.Id).OrderBy(x=>x.Date))yield return "Urlaub: "+l.Date.ToString("dd.MM.yyyy");
     foreach(var c in book.Closings.Where(x=>x.Person==p.Id).OrderBy(x=>x.Month)){
       yield return "Abschluss "+c.Month.ToString("MM.yyyy")+"   Arbeit "+c.Worked+" min   Auszahlung "+c.Amount.ToString("C")+"   Übertrag "+c.Carry+" min";
     }
   }
 }
 static string Digest(byte[] data){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(data));}
 public static void Write(string path,Ledger book){
   byte[] payload;
   using(var xml=new MemoryStream()){new XmlSerializer(typeof(Ledger)).Serialize(xml,book);payload=xml.ToArray();}
   var lines=new List<string>();
   foreach(var line in Lines(book)){for(int pos=0;pos<Math.Max(1,line.Length);pos+=78)lines.Add(line.Substring(pos,Math.Min(78,line.Length-pos)));}
   int pages=(lines.Count+43)/44;
   using(var pdf=new MemoryStream()){
     var offsets=new List<long>{0};
     Action<string> put=value=>{var data=Latin.GetBytes(value);pdf.Write(data,0,data.Length);};
     Action<int> begin=id=>{offsets.Add(pdf.Position);put(id+" 0 obj\n");};
     put("%PDF-1.7\n");begin(1);put("<< /Type /Catalog /Pages 2 0 R /Names << /EmbeddedFiles << /Names [(Datensicherung.xml) 4 0 R] >> >> >>\nendobj\n");
     begin(2);put("<< /Type /Pages /Count "+pages+" /Kids ["+String.Join(" ",Enumerable.Range(0,pages).Select(i=>(6+i*2)+" 0 R").ToArray())+"] >>\nendobj\n");
     begin(3);put("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\nendobj\n");
     begin(4);put("<< /Type /Filespec /F (Datensicherung.xml) /EF << /F 5 0 R >> >>\nendobj\n");
     begin(5);put("<< /Type /EmbeddedFile /Length "+payload.Length+" >>\nstream\n");long start=pdf.Position;
     pdf.Write(payload,0,payload.Length);put("\nendstream\nendobj\n");
     for(int i=0;i<pages;i++){
       int id=6+i*2;begin(id);put("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents "+(id+1)+" 0 R >>\nendobj\n");
       var text=new StringBuilder("0.06 0.19 0.18 rg BT /F1 22 Tf 42 790 Td (Don Camillo) Tj ET\nBT /F1 10 Tf 42 762 Td 15 TL\n");
       foreach(var line in lines.Skip(i*44).Take(44))text.Append("("+Escape(line)+") Tj T*\n");
       text.Append("ET\nBT /F1 10 Tf 42 45 Td (Personalverwaltung  |  Seite "+(i+1)+" / "+pages+") Tj ET\n");
       string body=text.ToString();begin(id+1);put("<< /Length "+Latin.GetByteCount(body)+" >>\nstream\n"+body+"endstream\nendobj\n");
     }
     long xref=pdf.Position;put("xref\n0 "+offsets.Count+"\n0000000000 65535 f \n");
     foreach(long offset in offsets.Skip(1))put(offset.ToString("0000000000")+" 00000 n \n");
     put("trailer\n<< /Size "+offsets.Count+" /Root 1 0 R >>\n%DonCamilloBackup "+start+" "+payload.Length+" "+Digest(payload)+"\nstartxref\n"+xref+"\n%%EOF\n");
     string tmp=path+"."+Guid.NewGuid()+".tmp";
     try{File.WriteAllBytes(tmp,pdf.ToArray());if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}finally{if(File.Exists(tmp))File.Delete(tmp);}
   }
 }
 public static void WritePayroll(string path,Ledger book){
   var closings=book.Closings.OrderBy(x=>book.People.First(p=>p.Id==x.Person).Name).ToList();
   if(closings.Count==0)throw new IOException("Keine abgeschlossenen Abrechnungen vorhanden.");
   var month=closings[0].Month;
   if(closings.Any(x=>x.Month.Year!=month.Year||x.Month.Month!=month.Month))throw new IOException("Ein Bericht darf nur einen Abrechnungsmonat enthalten.");
   var lines=new List<string>{"LOHNABRECHNUNG · MONATSÜBERSICHT","Don Camillo  |  "+month.ToString("MMMM yyyy"),"",
     "Mitarbeitende                    Arbeitszeit     Auszahlung       Brutto      Übertrag"};
   int worked=0,paid=0,carry=0;decimal amount=0;
   foreach(var c in closings){
     var person=book.People.FirstOrDefault(p=>p.Id==c.Person);
     if(person==null)continue;
     worked+=c.Worked;paid+=c.Paid;carry+=c.Carry;amount+=c.Amount;
     var name=person.Name.Length>29?person.Name.Substring(0,29):person.Name;
     lines.Add(String.Format("{0,-30} {1,10} {2,12} {3,13} {4,10}",
       name,Hours(c.Worked),Hours(c.Paid),c.Amount.ToString("C"),Hours(c.Carry)));
   }
   lines.Add("");
   lines.Add(String.Format("{0,-30} {1,10} {2,12} {3,13} {4,10}",
     "Gesamt",Hours(worked),Hours(paid),amount.ToString("C"),Hours(carry)));
   lines.Add("");
   lines.Add("Erstellt am "+DateTime.Now.ToString("dd.MM.yyyy"));
   int pages=(lines.Count+39)/40;
   using(var pdf=new MemoryStream()){
     var offsets=new List<long>{0};
     Action<string> put=value=>{var data=Latin.GetBytes(value);pdf.Write(data,0,data.Length);};
     Action<int> begin=id=>{offsets.Add(pdf.Position);put(id+" 0 obj\n");};
     put("%PDF-1.4\n");
     begin(1);put("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
     begin(2);put("<< /Type /Pages /Count "+pages+" /Kids ["+String.Join(" ",Enumerable.Range(0,pages).Select(i=>(4+i*2)+" 0 R").ToArray())+"] >>\nendobj\n");
     begin(3);put("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\nendobj\n");
     for(int page=0;page<pages;page++){
       int id=4+page*2;
       begin(id);put("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 3 0 R >> >> /Contents "+(id+1)+" 0 R >>\nendobj\n");
       var content=new StringBuilder("0.06 0.19 0.18 rg BT /F1 20 Tf 40 545 Td (Don Camillo) Tj ET\n0 0 0 rg BT /F1 10 Tf 40 515 Td 18 TL\n");
       foreach(var line in lines.Skip(page*40).Take(40))content.Append("("+Escape(line)+") Tj T*\n");
       content.Append("ET\nBT /F1 9 Tf 40 25 Td (Personalverwaltung · Vertraulich · Seite "+(page+1)+" / "+pages+") Tj ET\n");
       string body=content.ToString();
       begin(id+1);put("<< /Length "+Latin.GetByteCount(body)+" >>\nstream\n"+body+"endstream\nendobj\n");
     }
     long xref=pdf.Position;put("xref\n0 "+offsets.Count+"\n0000000000 65535 f \n");
     foreach(long offset in offsets.Skip(1))put(offset.ToString("0000000000")+" 00000 n \n");
     put("trailer\n<< /Size "+offsets.Count+" /Root 1 0 R >>\nstartxref\n"+xref+"\n%%EOF\n");
     string tmp=path+"."+Guid.NewGuid()+".tmp";
     try{File.WriteAllBytes(tmp,pdf.ToArray());if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
     finally{if(File.Exists(tmp))File.Delete(tmp);}
   }
 }
 static string Hours(int value){return (value/60)+" Std. "+(value%60).ToString("00")+" Min.";} public static Ledger Read(string path){
   using(var stream=File.OpenRead(path)){
     int length=(int)Math.Min(512,stream.Length);stream.Seek(-length,SeekOrigin.End);
     var reader=new BinaryReader(stream);string tail=Latin.GetString(reader.ReadBytes(length));
     var marker=tail.Split('\n').LastOrDefault(x=>x.StartsWith("%DonCamilloBackup "));
     if(marker==null)throw new IOException("Dieses PDF enthält keine Don-Camillo-Sicherung.");
     var parts=marker.Split(' ');long start;int count;
     if(parts.Length!=4||!long.TryParse(parts[1],out start)||!int.TryParse(parts[2],out count)||start<0||count<=0||start>stream.Length-count)throw new IOException("Ungültige PDF-Sicherung.");
     stream.Position=start;var bytes=reader.ReadBytes(count);
     if(Digest(bytes)!=parts[3])throw new IOException("Die PDF-Sicherung ist beschädigt.");
     using(var xml=new MemoryStream(bytes))return (Ledger)new XmlSerializer(typeof(Ledger)).Deserialize(xml);
   }
 }
}}


