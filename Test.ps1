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
$tmp=Join-Path ([IO.Path]::GetTempPath()) ('doncamillo-test-'+[guid]::NewGuid())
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
