# VERIDEO Hesap Temizleyici - derleme. Visual Studio gerekmez: Windows'taki .NET Framework 4.8 derleyicisi kullanilir.
# Ciktilar bin\ altinda:
#   VERIDEO Hesap Temizleyici.exe          program (yonetici izni ister)
#   VERIDEO Hesap Temizleyici Kurulum.exe  tek dosya kurulum (programi icinde tasir)
#   HesapTemizleyici-test.exe              konsollu, yonetici istemeyen deneme surumu (/oztest, /liste)
$ErrorActionPreference = 'Stop'
$kok = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$src = Join-Path $kok 'src'
$bin = Join-Path $kok 'bin'
$as  = Join-Path $kok 'assets'
New-Item -ItemType Directory -Force $bin | Out-Null

$ortak = @('/nologo', '/codepage:65001', '/optimize+', '/warn:4',
  '/r:System.Web.Extensions.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll',
  "/resource:$as\logo.png,logo.png", "/resource:$as\verideo.ico,app.ico", "/win32icon:$as\verideo.ico")
$uygulama = 'Urun.cs','Tema.cs','Pencereler.cs','Json.cs','Veritabani.cs','Scan.cs','Sil.cs','Pencere.cs','OzTest.cs','Program.cs' | ForEach-Object { Join-Path $src $_ }
$program = Join-Path $bin 'VERIDEO Hesap Temizleyici.exe'

& $csc @ortak /target:winexe "/win32manifest:$src\app.manifest" "/out:$program" @uygulama
if ($LASTEXITCODE) { throw 'Program derlenemedi.' }
& $csc @ortak /target:exe "/out:$bin\HesapTemizleyici-test.exe" @uygulama
if ($LASTEXITCODE) { throw 'Deneme surumu derlenemedi.' }
& $csc @ortak /target:winexe "/win32manifest:$src\app.manifest" "/out:$bin\VERIDEO Hesap Temizleyici Kurulum.exe" `
  "/resource:$program,payload.exe" (Join-Path $src 'Urun.cs') (Join-Path $src 'Tema.cs') (Join-Path $src 'Kurulum.cs')
if ($LASTEXITCODE) { throw 'Kurulum derlenemedi.' }

Get-ChildItem $bin -Filter *.exe | ForEach-Object { '{0,-42} {1,6} KB' -f $_.Name, [int]($_.Length / 1KB) }
