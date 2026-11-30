using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// General Information about an assembly is controlled through the following 
// set of attributes. Change these attribute values to modify the information
// associated with an assembly.
[assembly: AssemblyTitle("BetterInjectionSystem")]
[assembly: AssemblyDescription("")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("")]
[assembly: AssemblyProduct("BetterInjectionSystem")]
[assembly: AssemblyCopyright("Copyright ©  2026")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

// Setting ComVisible to false makes the types in this assembly not visible 
// to COM components.  If you need to access a type in this assembly from 
// COM, set the ComVisible attribute to true on that type.
[assembly: ComVisible(false)]

// The following GUID is for the ID of the typelib if this project is exposed to COM
[assembly: Guid("78CF0F8D-2C4C-4D46-9AED-897941C43DF3")]

// Version information for an assembly consists of the following four values:
//
//      Major Version
//      Minor Version 
//      Build Number
//      Revision
//
// You can specify all the values or you can default the Build and Revision Numbers 
// by using the '*' as shown below:
// [assembly: AssemblyVersion("1.0.*")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

/*[assembly: InternalsVisibleTo("Unit-Tests, PublicKey=" +
                              "002400000480000014010000060200000024000052534131000800000100010029da84aada1a86" +
                              "61d7b6db56a5f1259d332a3876050daf3751296e8fac71565cdc16cf1751950e19e3d257340798" +
                              "63a47c529f568471e6d662c87d9b2164fd20590356637d23ba73d0e1a88a70d7f0c067cf126008" +
                              "4d6b4dc9bf427a2ff55f969244595082519fd48b6bae6a43ba1121573f31e43fdd42ad25712c63" +
                              "1beffc39db76067d315a7ee4e9d040a794b98ba709e81bfc329fc6f3530a57db828983f0fee5ce" +
                              "72c6e1c9ce0f1121cfe1fc9075ecdff7122a51d947c1efa4f6d26a2ed4a065f0df54f2e8c2ad11" +
                              "dc4af2d7d9efc300ad446477856f1f261a5ec214e7e2ca56dc4785b4caa6eb16492e20ce7fb683" +
                              "3339652aab3b1bc8e2875e025732ba")]*/
[assembly: InternalsVisibleTo("Unit-Tests")]
// The benchmarks clear the type info cache to compare cached against uncached injection.
[assembly: InternalsVisibleTo("Benchmark-tests")]
// The editor tooling (inspector window) shows the internal state of the container.
[assembly: InternalsVisibleTo("BetterInjectionSystem.Editor")]
