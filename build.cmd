@echo off
setlocal
cd /d "%~dp0"
set "fw=%windir%\Microsoft.NET\Framework64\v4.0.30319"
"%fw%\csc.exe" /nologo /codepage:65001 /target:winexe /out:VTMonitor.exe /resource:View.xaml,Main.xaml /lib:"%fw%\WPF" /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,System.Net.Http.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Security.dll,System.Web.Extensions.dll Monitor.cs Features.cs V3.cs Channels.cs Direct.cs Settings.cs Smtp.cs
