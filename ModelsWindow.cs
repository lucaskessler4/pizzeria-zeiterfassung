using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DonCamillo {
public partial class MainWindow {
 void ModelWindow(Person payrollPerson){
   if(book.People.Count==0){Staff();Note("Für ein Arbeitszeitmodell zuerst eine Personalakte anlegen.");return;}
   var content=new StackPanel{Margin=new Thickness(24)};
   var dialog=new Window{Owner=this,Title="Arbeitszeitmodelle",Width=540,Height=560,
     WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Brushes.White,
     Content=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
   content.Children.Add(new TextBlock{Text="Arbeitszeitmodelle",FontSize=26,FontWeight=FontWeights.SemiBold});
   Action<string,Control> add=(label,control)=>{
     content.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,10,0,4)});
     control.Height=40;content.Children.Add(control);
   };
   var people=new ComboBox{ItemsSource=book.People,SelectedItem=payrollPerson??current??book.People[0],IsEnabled=payrollPerson==null};
   var options=new ComboBox();
   var name=new TextBox();var wage=new TextBox();var budget=new TextBox();
   add("Mitarbeitende",people);add("Modell auswählen oder anlegen",options);add("Modellname",name);
   add("Stundenlohn (€)",wage);add("Monatliches Auszahlungsbudget (€)",budget);
   Action load=()=>{
     var person=(Person)people.SelectedItem;
     options.Items.Clear();options.Items.Add("Neues Modell");
     foreach(var item in book.Models.Where(x=>x.Person==person.Id))options.Items.Add(item);
     options.SelectedIndex=0;
   };
   options.SelectionChanged+=(s,e)=>{
     var item=options.SelectedItem as WorkModel;
     var rate=((Person)people.SelectedItem).Rates.Where(x=>x.From<=month).OrderBy(x=>x.From).LastOrDefault();
     name.Text=item==null?"":item.Name;budget.Text=item==null?"":item.Budget.ToString("0.00");
     wage.Text=item!=null?item.Wage.ToString("0.00"):rate==null?"":rate.Wage.ToString("0.00");
   };
   people.SelectionChanged+=(s,e)=>load();load();
   WorkModel result=null;
   ActionButton(content,"Modell speichern",()=>{
     var person=(Person)people.SelectedItem;var item=options.SelectedItem as WorkModel;
     string title=name.Text.Trim();Require(title.Length>0,"Bitte einen Modellnamen eingeben.");
     Require(!book.Models.Any(x=>x!=item&&x.Person==person.Id&&String.Equals(x.Name,title,StringComparison.CurrentCultureIgnoreCase)),"Dieser Modellname existiert bereits für diese Person.");
     decimal hourly=Number(wage,10000),cap=Number(budget,1000000);Require(hourly>0,"Bitte einen positiven Stundenlohn eingeben.");
     if(item==null){item=new WorkModel{Person=person.Id};book.Models.Add(item);}
     item.Name=title;item.Wage=hourly;item.Budget=cap;Save();result=item;dialog.DialogResult=true;
   });
   if(dialog.ShowDialog()==true&&payrollPerson!=null)Payroll(result);
 }
}}
