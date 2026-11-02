using System;using System.IO;using System.Threading;using System.Windows;
namespace DonCamillo {
public partial class App:Application {
 Mutex gate;
 protected override void OnStartup(StartupEventArgs e){base.OnStartup(e);bool first;gate=new Mutex(true,"Local\\DonCamilloPersonal",out first);if(!first){MessageBox.Show("Don Camillo ist bereits geöffnet.");Shutdown();return;}
 Thread.CurrentThread.CurrentCulture=new System.Globalization.CultureInfo("de-DE");
 try{new MainWindow().Show();}catch(Exception ex){MessageBox.Show(ex.Message,"Don Camillo");Shutdown();}}
}}
