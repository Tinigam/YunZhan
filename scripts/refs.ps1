$f="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("WindowsBase","PresentationCore","PresentationFramework","System.Xaml","System.Runtime","System.Runtime.WindowsRuntime","System.Runtime.InteropServices.WindowsRuntime","System.Web.Extensions","System.Security","System.Net.Http") | ForEach-Object {if(Test-Path "$f\WPF\$_.dll"){"/r:$f\WPF\$_.dll"}else{"/r:$f\$_.dll"}}
$refs+='/r:C:\Windows\System32\WinMetadata\Windows.Security.winmd','/r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd'
$refs+='/r:Microsoft.CSharp.dll'
