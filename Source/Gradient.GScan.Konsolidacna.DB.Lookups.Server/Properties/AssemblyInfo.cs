using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// General Information about an assembly is controlled through the following 
// set of attributes. Change these attribute values to modify the information
// associated with an assembly.
[assembly: AssemblyTitle("Gradient.GScan.Konsolidacna.DB.Lookups.Server")]
[assembly: AssemblyDescription("")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCulture("")]
[assembly: AssemblyDelaySign(false)]

// Setting ComVisible to false makes the types in this assembly not visible 
// to COM components.  If you need to access a type in this assembly from 
// COM, set the ComVisible attribute to true on that type.
[assembly: ComVisible(false)]
[assembly: CLSCompliant(false)]
// The following GUID is for the ID of the typelib if this project is exposed to COM
[assembly: Guid("739104EE-61F3-46C7-BAD5-5182685F97C4")]

// Atributy, ktorych hodnoty su spravovane pomocou TFS build a vo vyslednom vystupe mozu byt zmenene.
// Atributy sa zo suboru nesmu odstranit. Major a Minor verzia v atribute AssemblyInfoFile moze byt pouzita 
// v ramci TFS buildu na zistenie verzie produktu. 
[assembly: AssemblyCompany("Gradient")]
[assembly: AssemblyCopyright("(c) GRADIENT ECM s.r.o., All rights reserved.")]
#if X64
[assembly: AssemblyProduct("Gradient Slovakia GScanEnterprise (x64)")]
#elif X86
[assembly: AssemblyProduct("Gradient Slovakia GScanEnterprise (x86)")]
#elif ITANIUM
[assembly: AssemblyProduct("Gradient Slovakia GScanEnterprise (Itanium)")]
#else
[assembly: AssemblyProduct("Gradient - GScan - 4.5")]
#endif
// Verzia suboru - TFS build standardne doplni Build a Revision cislo verzie. 
[assembly: AssemblyFileVersion("4.5.7250.0")]

// ProductVersion - pocas buildu bude nastavene ako FileVersion + ProductTag. 
// Moze to byt lubovolny text - zadefinujeme vynimku pre CA2243 (bez toho by pocas TFS buildu by doslo ku generovanie warovania)
[assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2243:AttributeStringLiteralsShouldParseCorrectly", Justification = "AssemblyInformationalVersion does not need to be a parsable version")]
[assembly: AssemblyInformationalVersion("4.5.7250.0")]

// Atributy, ktorych hodnoty nie su spravovane pomocou TFS build.
[assembly: AssemblyVersion("3.5.0.0")]
[assembly: AssemblyTrademark("")]
