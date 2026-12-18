@echo off
rem Buduje bin\DUBAK-FileTools.exe kompilatorem wbudowanym w Windows (.NET Framework 4.8) i uruchamia diagnostyke.
rem Nie wymaga instalowania niczego ani uprawnien administratora. Kod wyjscia 0 = build i selftest OK.
chcp 65001 >nul
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set W=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF
set OUT=bin\DUBAK-FileTools.exe
if not exist bin mkdir bin
del /q "%OUT%" build.log selftest.txt 2>nul
echo BUILD %date% %time% > build.log
"%CSC%" /nologo /utf8output /target:winexe /platform:anycpu /optimize+ /codepage:65001 /out:"%OUT%" /win32icon:res\dubak.ico /win32manifest:app.manifest ^
 /r:System.dll /r:System.Core.dll /r:System.Xaml.dll /r:System.Xml.dll /r:System.IO.Compression.dll /r:"%W%\PresentationFramework.dll" /r:"%W%\PresentationCore.dll" /r:"%W%\WindowsBase.dll" ^
 /resource:res\BricolageGrotesque-Bold.ttf,font.BricolageGrotesque-Bold.ttf /resource:res\IBMPlexMono-Medium.ttf,font.IBMPlexMono-Medium.ttf /resource:res\IBMPlexMono-Regular.ttf,font.IBMPlexMono-Regular.ttf /resource:res\InstrumentSans-Bold.ttf,font.InstrumentSans-Bold.ttf /resource:res\InstrumentSans-Regular.ttf,font.InstrumentSans-Regular.ttf /resource:res\InstrumentSans-SemiBold.ttf,font.InstrumentSans-SemiBold.ttf /resource:res\encrypted-descriptor.zip,fixture.encrypted-descriptor.zip /resource:res\encrypted.zip,fixture.encrypted.zip /resource:res\long.zip,fixture.long.zip /resource:res\nested.zip,fixture.nested.zip /resource:res\plain.zip,fixture.plain.zip /resource:res\traversal.zip,fixture.traversal.zip /resource:res\zip64.zip,fixture.zip64.zip /resource:res\Ekstrakcja_Tekstu.py,Ekstrakcja_Tekstu.py /resource:res\dubak.ico,dubak.ico ^
 src\*.cs >> build.log 2>&1
set BUILDRC=%errorlevel%
echo EXIT %BUILDRC% >> build.log
if not exist "%OUT%" (type build.log & exit /b 1)
start /wait "" "%OUT%" --selftest
set TESTRC=%errorlevel%
echo SELFTEST %TESTRC% >> build.log
copy /y "%LOCALAPPDATA%\dubak.tech\FileTools\Raporty\selftest_last.txt" selftest.txt >nul
echo DONE >> build.log
type build.log
exit /b %TESTRC%
