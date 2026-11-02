using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace DonCamillo {
public partial class MainWindow:Window {
 Ledger book; Person current; WrapPanel row; DateTime month=new DateTime(DateTime.Today.Year,DateTime.Today.Month,1);
 public MainWindow(){InitializeComponent();book=File.Exists(Store.FileName)?Store.Load(Store.FileName):new Ledger();Login();}
 void Guard(Action action){try{action();}catch(Exception e){MessageBox.Show(this,e.Message,"Don Camillo",MessageBoxButton.OK,MessageBoxImage.Information);}}
 static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
 void ActionButton(Panel panel,string title,Action action){var b=new Button{Content=title,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Bottom};b.Click+=(s,e)=>Guard(action);panel.Children.Add(b);}
 void Page(string title,string detail){Body.Children.Clear();Body.Children.Add(new TextBlock{Text=title,FontSize=29,FontWeight=FontWeights.SemiBold});Note(detail);Row();}
 void Note(string text){Body.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,12)});}
 void Row(){row=new WrapPanel();Body.Children.Add(row);}
 T Field<T>(string label,T input) where T:Control {input.Height=40;if(double.IsNaN(input.Width))input.Width=184;input.VerticalContentAlignment=VerticalAlignment.Center;var box=new StackPanel{Margin=new Thickness(0,6,14,10)};box.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,0,0,4)});box.Children.Add(input);row.Children.Add(box);return input;}
 TextBox Text(string label,string value){return Field(label,new TextBox{Text=value});}
 DatePicker Date(string label,DateTime date){return Field(label,new DatePicker{SelectedDate=date});}
 static DateTime Pick(DatePicker d){Require(d.SelectedDate.HasValue,"Bitte ein Datum wählen.");return d.SelectedDate.Value.Date;}
 static int Whole(TextBox t,int max){int n;Require(int.TryParse(t.Text,out n)&&n>=0&&n<=max,"Bitte eine gültige ganze Zahl eingeben.");return n;}
 static decimal Number(TextBox t,decimal max){decimal n;Require(decimal.TryParse(t.Text,NumberStyles.AllowDecimalPoint,CultureInfo.CurrentCulture,out n)&&n>=0&&n<=max,"Bitte einen gültigen Betrag eingeben.");return n;}
 static string Hours(int n){return (n/60)+" Std. "+(n%60).ToString("00")+" Min.";}
 void Save(){try{Store.Save(book);}catch{book=File.Exists(Store.FileName)?Store.Load(Store.FileName):new Ledger();current=null;Login();throw;}}
 void Login(){
   Nav.Children.Clear();
   if(book.Hash==null){
     SetAdminPassword("123");
     Store.Save(book);
   }
   Page("Admin-Anmeldung","Melden Sie sich an, um das Schichtbuch und die Personalverwaltung zu öffnen.");
   var password=Field("Admin-Passwort",new PasswordBox{Width=268});
   Row();
   Action signIn=()=>{
     Require(book.Hash==book.Password(password.Password),"Das Passwort stimmt nicht.");
     password.Clear();
     Menu();
     Shifts();
   };
   ActionButton(row,"Anmelden",signIn);
   password.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter)Guard(signIn);};
   Note("ZUGANG VERWALTEN");
   Row();
   ActionButton(row,"IT-Support · Passwort zurücksetzen",SupportReset);
   password.Focus();
 }
 void SetAdminPassword(string password){
   book.Salt=Convert.ToBase64String(Guid.NewGuid().ToByteArray());
   book.Hash=book.Password(password);
 }
 static bool SupportVerified(string password){
   using(var derivation=new System.Security.Cryptography.Rfc2898DeriveBytes(password,Convert.FromBase64String("Z1gf4rPSFkGLtGhfcbcAAA=="),210000)){
     var candidate=derivation.GetBytes(32);
     var expected=Convert.FromBase64String("o3qIbQbOJ5dE5j/SOMZioxKbqaO89bwwlOpTmdZC3DM=");
     int difference=0;
     for(int i=0;i<candidate.Length;i++)difference|=candidate[i]^expected[i];
     return difference==0;
   }
 }
 void SupportReset(){
   if(!PasswordDialog(false))return;
   if(PasswordDialog(true)){
     Login();
     MessageBox.Show(this,"Das neue Admin-Passwort ist jetzt gültig.","Passwort geändert");
   }
 }
 bool PasswordDialog(bool reset){
   var panel=new StackPanel{Margin=new Thickness(26)};
   var dialog=new Window{Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,
     Title=reset?"Admin-Passwort ändern":"IT-Support bestätigen",Width=438,SizeToContent=SizeToContent.Height,
     ResizeMode=ResizeMode.NoResize,Content=panel,Background=Brushes.White,FontFamily=new FontFamily("Segoe UI"),FontSize=14};
   panel.Children.Add(new TextBlock{Text=dialog.Title,FontSize=24,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,18)});
   panel.Children.Add(new TextBlock{Text=reset?"Neues Admin-Passwort (mindestens 8 Zeichen)":"IT-Support-Passwort"});
   var first=new PasswordBox();panel.Children.Add(first);
   var repeat=new PasswordBox();
   if(reset){panel.Children.Add(new TextBlock{Text="Neues Passwort wiederholen",Margin=new Thickness(0,12,0,0)});panel.Children.Add(repeat);}
   var error=new TextBlock{Foreground=Brushes.Firebrick,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,6)};
   panel.Children.Add(error);
   var actions=new WrapPanel();panel.Children.Add(actions);
   var submit=new Button{Content=reset?"Passwort speichern":"Weiter",IsDefault=true};
   actions.Children.Add(submit);
   actions.Children.Add(new Button{Content="Abbrechen",IsCancel=true});
   submit.Click+=(s,e)=>Guard(()=>{
     if(reset){
       if(first.Password.Length<8||first.Password!=repeat.Password){error.Text="Mindestens acht Zeichen eingeben und beide Eingaben prüfen.";return;}
       SetAdminPassword(first.Password);
       Save();
     }else if(!SupportVerified(first.Password)){error.Text="Das Support-Passwort stimmt nicht.";first.Clear();first.Focus();return;}
     first.Clear();repeat.Clear();dialog.DialogResult=true;
   });
   dialog.Loaded+=(s,e)=>first.Focus();
   return dialog.ShowDialog()==true;
 }
 void Menu(){Nav.Children.Clear();ActionButton(Nav,"Schichten",Shifts);ActionButton(Nav,"Personal",Staff);ActionButton(Nav,"Arbeitszeitmodelle",()=>ModelWindow(null));ActionButton(Nav,"Urlaub",Vacation);ActionButton(Nav,"Monatsabschluss",CloseMonth);ActionButton(Nav,"Sicherung",Backup);ActionButton(Nav,"Sperren",Login);}
 bool PersonPicker(Action refresh){if(book.People.Count==0){Note("Legen Sie zuerst die erste Personalakte an.");ActionButton(Body,"Personalakte anlegen",()=>Edit(null));return false;}current=current??book.People[0];var box=Field("Mitarbeitende",new ComboBox{ItemsSource=book.People,SelectedItem=current});box.SelectionChanged+=(s,e)=>{if(box.SelectedItem!=null){current=(Person)box.SelectedItem;refresh();}};return true;}
 bool Locked(DateTime day){return book.Closings.Any(c=>c.Person==current.Id&&day<c.Month.AddMonths(1));}
 void Editable(DateTime day){Require(!Locked(day),"Dieser Zeitraum ist bereits abgeschlossen.");}
 bool Confirm(string prompt){return MessageBox.Show(this,prompt,"Don Camillo",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}
 void Staff(){Page("Personal","Team, Aufgaben und Konditionen");ActionButton(row,"+ Personalakte",()=>Edit(null));foreach(var p in book.People.OrderBy(x=>x.Name)){Row();ActionButton(row,p.Name+"   ·   "+p.Role,()=>Edit(p));}}
 void Edit(Person p){bool fresh=p==null;Page(fresh?"Neue Personalakte":p.Name,"Stundenlöhne gelten jeweils ab dem ersten Tag des gewählten Monats.");var name=Text("Name",fresh?"":p.Name);var role=Text("Rolle",fresh?"":p.Role);Row();var days=Text("Jahresurlaub in Tagen",fresh?"":p.Days.ToString());var opening=Text("Anfangsguthaben in Minuten",fresh?"0":p.Opening.ToString());opening.IsReadOnly=!fresh;var last=fresh?null:p.Rates.OrderBy(x=>x.From).Last();Row();var wage=Text("Stundenlohn (€)",fresh?"":last.Wage.ToString("0.00"));var from=Date("Lohn gültig ab Monat",fresh?month:last.From);ActionButton(Body,"Personalakte speichern",()=>{var n=name.Text.Trim();var r=role.Text.Trim();Require(n.Length>0&&r.Length>0,"Name und Rolle ausfüllen.");var w=Number(wage,10000);Require(w>0,"Stundenlohn muss positiv sein.");int d=Whole(days,366),o=Whole(opening,600000);var m=Pick(from);m=new DateTime(m.Year,m.Month,1);var person=p??new Person();var existing=person.Rates.FirstOrDefault(x=>x.From==m);if(existing==null||existing.Wage!=w){Require(!book.Closings.Any(c=>c.Person==person.Id&&m<=c.Month),"Der Lohn eines abgeschlossenen Monats ist gesperrt.");person.Rates.Remove(existing);person.Rates.Add(new Rate{From=m,Wage=w});}person.Name=n;person.Role=r;person.Days=d;person.Opening=o;if(fresh)book.People.Add(person);current=person;Save();Staff();});}
 static TimeSpan Clock(TextBox t){TimeSpan time;Require(TimeSpan.TryParseExact(t.Text.Trim(),new[]{"h\\:mm","hh\\:mm"},CultureInfo.InvariantCulture,out time)&&time.TotalHours<24,"Uhrzeit im Format HH:mm eingeben.");return time;}
 void Shifts(){Page("Schichtbuch","Arbeitsbeginn, Feierabend und Pausen je Person erfassen.");if(!PersonPicker(Shifts))return;Row();var day=Date("Schichtdatum",DateTime.Today);var start=Text("Beginn","17:00");var end=Text("Ende","23:00");var pause=Text("Pause (Minuten)","0");ActionButton(Body,"Schicht speichern",()=>{if(!Confirm("Schicht für "+current.Name+" am "+Pick(day).ToString("dd.MM.yyyy")+" von "+start.Text+" bis "+end.Text+" mit "+pause.Text+" Minuten Pause speichern und die gespeicherten Stunden öffnen?"))return;UpdateShift(null,day,start,end,pause);Save();month=new DateTime(Pick(day).Year,Pick(day).Month,1);MonthShifts();});
 }
 void Vacation(){Page("Urlaub","Je vorgesehenem Arbeitstag einen Urlaubstag buchen.");if(!PersonPicker(Vacation))return;int year=DateTime.Today.Year;int used=book.Leaves.Count(x=>x.Person==current.Id&&x.Date.Year==year);Note(year+"   ·   Anspruch "+current.Days+" Tage   ·   Gebucht "+used+"   ·   Rest "+(current.Days-used));Row();var day=Date("Urlaubstag",DateTime.Today);ActionButton(Body,"Urlaubstag buchen",()=>{var d=Pick(day);Editable(d);Require(!book.Leaves.Any(x=>x.Person==current.Id&&x.Date==d),"Dieser Tag ist bereits gebucht.");Require(!book.Shifts.Any(x=>x.Person==current.Id&&x.Start<d.AddDays(1)&&x.End>d),"An diesem Tag ist eine Schicht eingetragen.");book.Leaves.Add(new Leave{Person=current.Id,Date=d});Save();Vacation();});foreach(var l in book.Leaves.Where(x=>x.Person==current.Id).OrderByDescending(x=>x.Date)){Row();row.Children.Add(new TextBlock{Text=l.Date.ToLongDateString()+"     ",VerticalAlignment=VerticalAlignment.Center});if(!Locked(l.Date))ActionButton(row,"Stornieren",()=>{if(Confirm("Urlaubstag stornieren?")){book.Leaves.Remove(l);Save();Vacation();}});}}
 void UpdateShift(Shift original,DatePicker day,TextBox start,TextBox end,TextBox pause){var a=Pick(day)+Clock(start);var b=Pick(day)+Clock(end);Require(a!=b,"Beginn und Ende sind identisch.");if(b<a)b=b.AddDays(1);Editable(a);int rest=String.IsNullOrWhiteSpace(pause.Text)?0:Whole(pause,1439);Require(rest<(b-a).TotalMinutes,"Die Pause muss kürzer als die Schicht sein.");Require(!book.Shifts.Any(x=>x!=original&&x.Person==current.Id&&x.Start<b&&x.End>a),"Die Schicht überschneidet sich mit einer vorhandenen Schicht.");Require(!book.Leaves.Any(x=>x.Person==current.Id&&x.Date<b&&x.Date.AddDays(1)>a),"Für diesen Zeitraum ist Urlaub eingetragen.");var shift=original??new Shift(); shift.Person=current.Id; shift.Start=a; shift.End=b; shift.Pause=rest; if(original==null)book.Shifts.Add(shift);}
 string monthFilter="";
 int monthSort;
 void CloseMonth(){
   Page("Monatsabschluss","Geleistete Zeit nach Abzug der Pausen. Nachtschichten zählen zum Startdatum.");
   var dates=book.Shifts.Select(x=>x.Start).Concat(book.Closings.Select(x=>x.Month)).Concat(book.People.SelectMany(x=>x.Rates).Select(x=>x.From)).Concat(new[]{DateTime.Today,month}).ToList();
   var first=dates.Min();first=new DateTime(first.Year,first.Month,1).AddMonths(-1);
   var last=dates.Max().AddMonths(12);
   var months=Enumerable.Range(0,12*(last.Year-first.Year)+last.Month-first.Month+1).Select(i=>first.AddMonths(i)).Reverse().ToArray();
   var date=Field("Abrechnungsmonat",new ComboBox{ItemsSource=months,ItemStringFormat="MMMM yyyy",Language=System.Windows.Markup.XmlLanguage.GetLanguage("de-DE"),SelectedItem=month});
   var filter=Text("Name oder Rolle suchen",monthFilter);
   var sort=Field("Sortieren nach",new ComboBox{ItemsSource=new[]{"Name (A–Z)","Stunden (absteigend)","Stunden (aufsteigend)"},SelectedIndex=monthSort});
   var list=new ListView{SelectionMode=SelectionMode.Multiple,Margin=new Thickness(0,12,0,6),MaxHeight=390};
   var view=new GridView();
   foreach(var column in new[]{"Name","Rolle","Arbeitszeit","Schichten","Status"}){
     view.Columns.Add(new GridViewColumn{Header=column,Width=column=="Name"?180:120,DisplayMemberBinding=new System.Windows.Data.Binding(column)});
   }
   list.View=view;Body.Children.Add(list);
   Action refresh=()=>{
     monthFilter=filter.Text; monthSort=sort.SelectedIndex;
     var items=book.People.Select(p=>{
       var shifts=book.Shifts.Where(x=>x.Person==p.Id&&x.Start>=month&&x.Start<month.AddMonths(1)).ToList();
       int minutes=shifts.Sum(x=>x.Minutes);
       return new {Person=p,Name=p.Name,Rolle=p.Role,Minutes=minutes,Arbeitszeit=Hours(minutes),Schichten=shifts.Count,Status=book.Closings.Any(c=>c.Person==p.Id&&c.Month==month)?"Abgeschlossen":"Offen"};
     }).Where(x=>(x.Name+" "+x.Rolle).IndexOf(monthFilter.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0);
     var ordered=items.OrderBy(x=>x.Name);
     if(monthSort==1)ordered=items.OrderByDescending(x=>x.Minutes).ThenBy(x=>x.Name);
     if(monthSort==2)ordered=items.OrderBy(x=>x.Minutes).ThenBy(x=>x.Name);
     var rows=ordered.ToList();list.ItemsSource=rows;list.SelectedValuePath="Person";list.SelectedValue=current;
     if(list.SelectedIndex<0&&rows.Count>0)list.SelectedIndex=0;
   };
   date.SelectionChanged+=(s,e)=>{if(date.SelectedItem!=null){month=(DateTime)date.SelectedItem;refresh();}};
   filter.TextChanged+=(s,e)=>refresh();sort.SelectionChanged+=(s,e)=>refresh();refresh();
   Action select=()=>{Require(list.SelectedItems.Count==1,"Bitte für diese Aktion genau eine Person auswählen.");current=list.SelectedValue as Person;Require(current!=null,"Bitte eine Person auswählen.");};
   Row();ActionButton(row,"Arbeitszeiten bearbeiten",()=>{select();MonthShifts();});
   ActionButton(row,"Abrechnung öffnen",()=>{select();Payroll();});
   ActionButton(row,"Abgeschlossene anzeigen / exportieren",()=>{var people=list.SelectedItems.Cast<object>().Select(x=>(Person)x.GetType().GetProperty("Person").GetValue(x,null)).ToArray();Require(people.Length>0,"Bitte Mitarbeitende auswählen.");Require(people.All(p=>book.Closings.Any(c=>c.Person==p.Id&&c.Month==month)),"Bitte ausschließlich abgeschlossene Abrechnungen auswählen.");Completed(people);});
 }
 void MonthShifts(){
   Page("Arbeitszeiten",current.Name+"   ·   "+month.ToString("MMMM yyyy"));
   ActionButton(row,"Zur Monatsübersicht",CloseMonth);
   var shifts=book.Shifts.Where(x=>x.Person==current.Id&&x.Start>=month&&x.Start<month.AddMonths(1)).OrderBy(x=>x.Start).ToList();
   Note("Geleistet: "+Hours(shifts.Sum(x=>x.Minutes)));
   if(!Locked(month))ShiftForm(null);
   foreach(var shift in shifts){
     Note(shift.Start.ToString("dd.MM.yyyy   HH:mm")+" – "+shift.End.ToString("dd.MM. HH:mm")+"   ·   Pause "+shift.Pause+" min   ·   "+Hours(shift.Minutes));
     if(!Locked(month))ShiftForm(shift);
   }
 }
 void ShiftForm(Shift shift){
   Row();var day=Date(shift==null?"Neue Schicht":"Schichtdatum",shift==null?month:shift.Start.Date);
   var start=Text("Beginn",shift==null?"17:00":shift.Start.ToString("HH:mm"));
   var end=Text("Ende",shift==null?"23:00":shift.End.ToString("HH:mm"));
   var pause=Text("Pause (Minuten)",shift==null?"0":shift.Pause.ToString());
   ActionButton(row,shift==null?"Hinzufügen":"Änderung speichern",()=>{
     Require(Pick(day)>=month&&Pick(day)<month.AddMonths(1),"Bitte ein Datum im ausgewählten Monat wählen.");
     UpdateShift(shift,day,start,end,pause);Save();MonthShifts();
   });
 }
 void Payroll(){Payroll(null);}
 void Payroll(WorkModel chosen){
   Page("Abrechnung",current.Name+"   ·   "+month.ToString("MMMM yyyy"));
   ActionButton(row,"Zur Monatsübersicht",CloseMonth);var saved=book.Closings.FirstOrDefault(c=>c.Person==current.Id&&c.Month==month);
 if(saved!=null){Summary(saved);Note("Abgeschlossen");return;}Row();var models=new ComboBox();models.Items.Add("Manuelle Eingabe");foreach(var item in book.Models.Where(x=>x.Person==current.Id))models.Items.Add(item);
 Field("Arbeitszeitmodell",models);models.SelectedItem=(object)chosen??models.Items[0];
 var limit=Text("Auszahlungsbudget (€)",chosen==null?"":chosen.Budget.ToString("0.00"));
 models.SelectionChanged+=(s,e)=>{var item=models.SelectedItem as WorkModel;limit.Text=item==null?"":item.Budget.ToString("0.00");};
 ActionButton(row,"+ Modell hinzufügen",()=>ModelWindow(current));Note("Den Betrag aus der Lohnabrechnung für diese Person übernehmen. Urlaubsentgelt und andere Entgeltbestandteile vorab berücksichtigen. Guthaben wird hier zum Stundenlohn des Abrechnungsmonats bewertet.");ActionButton(Body,"Vorschau berechnen",()=>{var c=book.Preview(current,month,Number(limit,1000000),models.SelectedItem as WorkModel);var previous=book.Closings.Where(x=>x.Person==current.Id).OrderBy(x=>x.Month).LastOrDefault();Require(previous==null||month==previous.Month.AddMonths(1),"Bitte unmittelbar nach dem letzten abgeschlossenen Monat fortfahren.");Require(previous!=null||!book.Shifts.Any(x=>x.Person==current.Id&&x.Start<month),"Bitte zuerst den frühesten Monat mit Arbeitszeiten abschließen.");Page("Abschluss prüfen",current.Name+"   ·   "+month.ToString("MMMM yyyy"));Summary(c);ActionButton(Body,"Zurück zur Eingabe",CloseMonth);ActionButton(Body,"Monat verbindlich abschließen",()=>{Require(month.AddMonths(1)<=DateTime.Today,"Der laufende Monat kann erst nach Monatsende abgeschlossen werden.");if(Confirm("Diesen Monat abschließen und gegen Änderungen sperren?")){book.Closings.Add(c);Save();CloseMonth();}});});}
 void Completed(Person[] people){
   Page("Abgeschlossene Abrechnungen",month.ToString("MMMM yyyy")+"   ·   "+people.Length+" Mitarbeitende");
   ActionButton(row,"Zur Monatsübersicht",CloseMonth);
   var snapshot=new Ledger();
   foreach(var person in people){
     var closing=book.Closings.Single(c=>c.Person==person.Id&&c.Month==month);
     Note(person.Name+"   ·   "+person.Role);Summary(closing);
     snapshot.People.Add(new Person{Id=person.Id,Name=person.Name,Role=person.Role});
     snapshot.Closings.Add(closing);
     snapshot.Shifts.AddRange(book.Shifts.Where(x=>x.Person==person.Id&&x.Start>=month&&x.Start<month.AddMonths(1)));
   }
   ActionButton(Body,"Abgeschlossene Abrechnungen als PDF exportieren",()=>{
     var file=new SaveFileDialog{Filter="PDF-Bericht|*.pdf",FileName="DonCamillo-Abschluss-"+month.ToString("yyyy-MM")+".pdf"};
     if(file.ShowDialog()==true)PdfBackup.Write(file.FileName,snapshot);
   });
 } void Summary(Closing c){if(c.ModelName!=null)Note(c.ModelName+"   ·   "+c.HourlyWage.ToString("C")+" / Std.");Note("Guthaben zu Monatsbeginn     "+Hours(c.Opening));Note("Geleistete Arbeit     "+Hours(c.Worked));Note("Zur Auszahlung     "+Hours(c.Paid)+"     ·     "+c.Amount.ToString("C"));Note("Übertrag in den Folgemonat     "+Hours(c.Carry));}
 void Backup(){Page("Datensicherung","Eine PDF-Sicherung lässt sich lesen und hier wiederherstellen. Eine .db-Datei enthält denselben Datenbestand als reine Datenbank. Beide enthalten vertrauliche Personaldaten.");ActionButton(row,"Als PDF sichern",()=>{var d=new SaveFileDialog{Filter="PDF-Sicherung|*.pdf",FileName="DonCamillo-"+DateTime.Today.ToString("yyyy-MM-dd")+".pdf"};if(d.ShowDialog()==true){PdfBackup.Write(d.FileName,book);Note("PDF mit Bericht und eingebetteter Datensicherung gespeichert.");}});ActionButton(row,"Datenbank sichern",()=>{var d=new SaveFileDialog{Filter="Don-Camillo-Sicherung|*.db",FileName="DonCamillo-"+DateTime.Now.ToString("yyyy-MM-dd-HHmm")+".db"};if(d.ShowDialog()==true){File.Copy(Store.FileName,d.FileName,true);Note("Sicherung erstellt.");}});ActionButton(row,"Sicherung wiederherstellen",()=>{var d=new OpenFileDialog{Filter="Don-Camillo-Sicherung|*.db;*.pdf"};if(d.ShowDialog()!=true)return;var restored=Path.GetExtension(d.FileName).Equals(".pdf",StringComparison.OrdinalIgnoreCase)?PdfBackup.Read(d.FileName):Store.Load(d.FileName);Require(restored.Hash!=null&&restored.Salt!=null,"Keine gültige Admin-Konfiguration.");if(Confirm("Aktuellen Bestand ersetzen? Vorher wird eine lokale Rücksicherung erstellt.")){File.Copy(Store.FileName,Path.Combine(Store.Folder,"Vor-Wiederherstellung-"+Guid.NewGuid()+".db"));Store.Save(restored);book=restored;current=null;Login();}});}
}}





