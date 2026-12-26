using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Security.Credentials.UI;
using System.Threading.Tasks;
[ComImport,Guid("39E050C3-4E74-441A-8DC0-B81104DF949C"),InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
interface IVerify {
 [return:MarshalAs(UnmanagedType.IInspectable)]
 object RequestVerificationForWindowAsync(IntPtr hwnd,[MarshalAs(UnmanagedType.HString)] string message,ref Guid iid);
}
class Hello{ static async Task<T> Wait<T>(IAsyncOperation<T> op){while(op.Status==AsyncStatus.Started)await Task.Delay(120);return op.GetResults();}
 internal static IVerify Factory(){return (IVerify)WindowsRuntimeMarshal.GetActivationFactory(typeof(UserConsentVerifier));}
 public static Task<UserConsentVerifierAvailability> Status(){return Wait(UserConsentVerifier.CheckAvailabilityAsync());} public static async Task<bool> Available(){return await Wait(UserConsentVerifier.CheckAvailabilityAsync())==UserConsentVerifierAvailability.Available && Factory()!=null;}
 public static async Task<bool> Verify(IntPtr hwnd){
 Guid g=new Guid("FD596FFD-2318-558F-9DBE-D21DF43764A5");
 return await Wait((IAsyncOperation<UserConsentVerificationResult>)Factory().RequestVerificationForWindowAsync(hwnd,"验证身份以使用云栈",ref g))==UserConsentVerificationResult.Verified;
 }
}



