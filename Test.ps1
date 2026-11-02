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
