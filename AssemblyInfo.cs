using System.Reflection;

[assembly: AssemblyTitle("Desk Cat")]
[assembly: AssemblyProduct("Desk Cat")]
[assembly: AssemblyDescription("Interactive Windows desktop cats with keyboard, mouse and idle sleep animations")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]
[assembly: AssemblyInformationalVersion(DeskCat.AppVersion.Current)]

namespace DeskCat {
    public static class AppVersion {
        public const string Current = "0.2.0";
    }
}
