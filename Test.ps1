$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path 'bin/Release/DonCamillo.exe'))
$book=New-Object DonCamillo.Ledger
$p=New-Object DonCamillo.Person
$p.Opening=480
$r=New-Object DonCamillo.Rate
$r.From=[datetime]'2026-01-01'
$r.Wage=15
$p.Rates.Add($r)
$book.People.Add($p)
foreach($day in 1..6){
 $s=New-Object DonCamillo.Shift
 $s.Person=$p.Id
 $s.Start=([datetime]'2026-01-01').AddDays($day).AddHours(20)
 $s.End=$s.Start.AddHours(6.5)
 $s.Pause=30
 $book.Shifts.Add($s)
}
$c=$book.Preview($p,[datetime]'2026-01-01',600)
if($c.Worked -ne 2160 -or $c.Carry -ne 240 -or $c.Amount -ne 600){throw 'January'}
$book.Closings.Add($c)
$c=$book.Preview($p,[datetime]'2026-02-01',600)
if($c.Carry -ne 0 -or $c.Paid -ne 240 -or $c.Amount -ne 60){throw 'February'}
$tmp=Join-Path ((Get-Location).Path) ('doncamillo-test-'+[guid]::NewGuid())
[IO.Directory]::CreateDirectory($tmp) | Out-Null
$type=$assembly.GetType('DonCamillo.Store')
$type.GetField('Folder').SetValue($null,$tmp)
$type.GetField('FileName').SetValue($null,(Join-Path $tmp 'Test.db'))
[DonCamillo.Store]::Save($book)
$copy=[DonCamillo.Store]::Load((Join-Path $tmp 'Test.db'))
if($copy.Shifts.Count -ne 6 -or $copy.Closings[0].Carry -ne 240){throw 'SQLite round trip'}
$app=New-Object DonCamillo.App
$app.InitializeComponent()
$window=New-Object DonCamillo.MainWindow
if($window.Title -notlike '*Don Camillo*'){throw 'Window initialization'}
'PASS: night shifts, breaks, rollover, SQLite persistence, WPF window initialization'
$p.Name='Anna'; $p.Role='Service'
$other=New-Object DonCamillo.Person
$other.Name='Bruno'; $other.Role='Küche'
$book.People.Add($other)
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$wt=$window.GetType()
$wt.GetField('book',$flags).SetValue($window,$book)
$wt.GetField('month',$flags).SetValue($window,[datetime]'2026-01-01')
$wt.GetMethod('CloseMonth',$flags).Invoke($window,@())
$body=$window.FindName('Body')
$list=@($body.Children | Where-Object {$_ -is [Windows.Controls.ListView]})[0]
if($list.Items.Count -ne 2 -or $list.Items[0].Minutes -ne 2160){throw 'Monthly roster'}
$controls=$body.Children[2].Children
$controls[2].Children[1].SelectedIndex=2
if($list.Items[0].Name -ne 'Bruno'){throw 'Numeric sort'}
$controls[1].Children[1].Text='Service'
if($list.Items.Count -ne 1 -or $list.SelectedValue.Name -ne 'Anna'){throw 'Roster filter or selection'}
$book.Closings.Clear()
$wt.GetField('current',$flags).SetValue($window,$p)
$wt.GetMethod('MonthShifts',$flags).Invoke($window,@())
$form=$body.Children[6]
$form.Children[3].Children[1].Text='45'
$form.Children[4].RaiseEvent((New-Object Windows.RoutedEventArgs([Windows.Controls.Button]::ClickEvent)))
if($book.Shifts.Count -ne 6 -or $book.Shifts[0].Minutes -ne 345){throw 'Shift edit'}
'PASS: monthly roster, numeric sorting, filter, edit existing shift'
$auth=$wt.GetMethod('SupportVerified',[Reflection.BindingFlags]'Static,NonPublic')
if($auth.Invoke($null,@('123'))){throw 'Admin password granted support access'}
if($env:DONCAMILLO_VERIFY_SUPPORT -and !$auth.Invoke($null,@($env:DONCAMILLO_VERIFY_SUPPORT))){throw 'Support verification'}
$wt.GetMethod('Login',$flags).Invoke($window,@())
if($book.Hash -ne $book.Password('123')){throw 'Initial credential'}
$wt.GetMethod('SetAdminPassword',$flags).Invoke($window,@('Testpasswort-2026'))
[DonCamillo.Store]::Save($book)
$reopened=New-Object DonCamillo.MainWindow
$existing=$wt.GetField('book',$flags).GetValue($reopened)
if($existing.Hash -ne $existing.Password('Testpasswort-2026') -or $existing.Hash -eq $existing.Password('123')){throw 'Existing credential changed on startup'}
'PASS: initial login, support verification and persisted password change'
$model=New-Object DonCamillo.WorkModel
$model.Name='Abenddienst'; $model.Person=$p.Id; $model.Wage=20; $model.Budget=200
$book.Models.Add($model)
$result=$book.Preview($p,[datetime]'2026-01-01',200,$model)
if($result.Paid -ne 600 -or $result.ModelName -ne 'Abenddienst'){throw 'Model payroll rate'}
$pdf=$assembly.GetType('DonCamillo.PdfBackup')
$file=Join-Path $tmp 'Sicherung.pdf'
$pdf.GetMethod('Write').Invoke($null,@([string]$file,$book.PSObject.BaseObject))
$recovered=$pdf.GetMethod('Read').Invoke($null,@([string]$file))
if($recovered.Models.Count -ne 1 -or $recovered.Hash -ne $book.Hash -or $recovered.Shifts.Count -ne $book.Shifts.Count){throw 'PDF restore'}
$wt.GetMethod('CloseMonth',$flags).Invoke($window,@())
$picker=$body.Children[2].Children[0].Children[1]
$picker.SelectedItem=[datetime]'2026-02-01'
$list=@($body.Children | Where-Object {$_ -is [Windows.Controls.ListView]})[0]
if($list.Items[0].Minutes -ne 0 -or $wt.GetField('month',$flags).GetValue($window).Month -ne 2){throw 'Month selection'}
'PASS: PDF backup and restore, model wage, month dropdown'



$wt.GetMethod('Login',$flags).Invoke($window,@())
$password=$body.Children[2].Children[0].Children[1]
$password.Password='123'
$window.Measure((New-Object Windows.Size(1120,760)))
$window.Arrange((New-Object Windows.Rect(0,0,1120,760)))
$window.UpdateLayout()
$password.ApplyTemplate() | Out-Null
$password.Measure((New-Object Windows.Size(268,48)))
$password.Arrange((New-Object Windows.Rect(0,0,268,48)))
$password.UpdateLayout()
$hostControl=$password.Template.FindName('PART_ContentHost',$password)
if($password.PasswordChar -ne '*' -or $hostControl.ActualHeight -lt 24){throw 'Password glyph area is clipped'}
$wt.GetMethod('Shifts',$flags).Invoke($window,@())
if($body.Children.Count -ne 5){throw 'Unexpected shift history in entry form'}
'PASS: password mask and input height, shift entry without history'



$wt.GetField('monthFilter',$flags).SetValue($window,'')
$wt.GetMethod('CloseMonth',$flags).Invoke($window,@())
$list=@($body.Children | Where-Object {$_ -is [Windows.Controls.ListView]})[0]
if($list.SelectionMode -ne [Windows.Controls.SelectionMode]::Multiple){throw 'Click selection mode'}
$list.SelectedItems.Clear()
$list.SelectedItems.Add($list.Items[0]) | Out-Null
$list.SelectedItems.Add($list.Items[1]) | Out-Null
if($list.SelectedItems.Count -ne 2){throw 'Multiple selection'}
$monthValue=[datetime]'2026-01-01'
$wt.GetField('month',$flags).SetValue($window,$monthValue)
$book.Closings.Add($book.Preview($p,$monthValue,200,$model))
$wt.GetMethod('Completed',$flags).Invoke($window,(,[DonCamillo.Person[]]@($p)))
if($body.Children.Count -lt 8){throw 'Completed view'}
'PASS: multiple selection and completed month report view'


