using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Xml.Serialization;

namespace DonCamillo {
public class Person { public string Id=Guid.NewGuid().ToString(); public string Name,Role; public int Days,Opening; public List<Rate> Rates=new List<Rate>(); public override string ToString(){return Name;} }
public class Rate { public DateTime From; public decimal Wage; }
public class Shift { public string Person; public DateTime Start,End; public int Pause; public int Minutes { get { return (int)(End-Start).TotalMinutes-Pause; } } }
public class Leave { public string Person; public DateTime Date; }
public class WorkModel { public string Name,Person; public decimal Budget,Wage; public override string ToString(){return Name;} }
public class Closing { public string ModelName; public decimal HourlyWage; public string Person; public DateTime Month; public int Opening,Worked,Paid,Carry; public decimal Amount,Limit; }
public class Ledger {
 public List<WorkModel> Models=new List<WorkModel>();
 public string Salt,Hash; public List<Person> People=new List<Person>(); public List<Shift> Shifts=new List<Shift>(); public List<Leave> Leaves=new List<Leave>(); public List<Closing> Closings=new List<Closing>();
 public string Password(string password){using(var k=new Rfc2898DeriveBytes(password,Convert.FromBase64String(Salt),210000))return Convert.ToBase64String(k.GetBytes(32));}
 public Closing Preview(Person p,DateTime month,decimal limit){return Preview(p,month,limit,null);}
 public Closing Preview(Person p,DateTime month,decimal limit,WorkModel model){
 var previous=Closings.Where(c=>c.Person==p.Id && c.Month<month).OrderBy(c=>c.Month).LastOrDefault();
 int opening=previous==null?p.Opening:previous.Carry;
 var rate=p.Rates.Where(r=>r.From<=month).OrderBy(r=>r.From).LastOrDefault();
 if(model!=null && model.Person!=p.Id)throw new Exception("Das Modell gehört zu einer anderen Person.");
 decimal wage=model==null?(rate==null?0:rate.Wage):model.Wage;
 if(wage<=0)throw new Exception("Für diesen Monat fehlt ein Stundenlohn.");
 int worked=Shifts.Where(s=>s.Person==p.Id && s.Start>=month && s.Start<month.AddMonths(1)).Sum(s=>s.Minutes);
 int paid=(int)Math.Min(opening+worked,Math.Floor(limit*60/wage));
 return new Closing{ModelName=model==null?null:model.Name,HourlyWage=wage,Person=p.Id,Month=month,Opening=opening,Worked=worked,Paid=paid,Carry=opening+worked-paid,Amount=Math.Round(paid*wage/60,2,MidpointRounding.AwayFromZero),Limit=limit};
 }
}
public static class Store {
 public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DonCamillo");
 public static readonly string FileName=Path.Combine(Folder,"Personal.db");
 [DllImport("winsqlite3",CharSet=CharSet.Unicode)] static extern int sqlite3_open16(string file,out IntPtr db);
 [DllImport("winsqlite3")] static extern int sqlite3_close(IntPtr db);
 [DllImport("winsqlite3",CharSet=CharSet.Ansi)] static extern int sqlite3_exec(IntPtr db,string sql,IntPtr cb,IntPtr arg,IntPtr error);
 [DllImport("winsqlite3",CharSet=CharSet.Unicode)] static extern int sqlite3_prepare16_v2(IntPtr db,string sql,int len,out IntPtr stmt,IntPtr tail);
 [DllImport("winsqlite3")] static extern int sqlite3_step(IntPtr stmt);
 [DllImport("winsqlite3")] static extern IntPtr sqlite3_column_text16(IntPtr stmt,int col);
 [DllImport("winsqlite3")] static extern int sqlite3_finalize(IntPtr stmt);
 static void Check(int n){if(n!=0)throw new IOException("Datenbankzugriff fehlgeschlagen ("+n+").");}
 public static Ledger Load(string path){IntPtr db;Check(sqlite3_open16(path,out db));try{IntPtr stmt;Check(sqlite3_prepare16_v2(db,"SELECT content FROM ledger WHERE id=1",-1,out stmt,IntPtr.Zero));try{if(sqlite3_step(stmt)!=100)throw new IOException("Ungültige Sicherung.");var data=Convert.FromBase64String(Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0)));using(var ms=new MemoryStream(data))return (Ledger)new XmlSerializer(typeof(Ledger)).Deserialize(ms);}finally{sqlite3_finalize(stmt);}}finally{sqlite3_close(db);}}
 public static void Save(Ledger ledger){Directory.CreateDirectory(Folder);using(var ms=new MemoryStream()){new XmlSerializer(typeof(Ledger)).Serialize(ms,ledger);IntPtr db;Check(sqlite3_open16(FileName,out db));try{Check(sqlite3_exec(db,"BEGIN IMMEDIATE; CREATE TABLE IF NOT EXISTS ledger(id INTEGER PRIMARY KEY,content TEXT NOT NULL); INSERT OR REPLACE INTO ledger VALUES(1,'"+Convert.ToBase64String(ms.ToArray())+"'); COMMIT;",IntPtr.Zero,IntPtr.Zero,IntPtr.Zero));}finally{sqlite3_close(db);}}}
}
}

