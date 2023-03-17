//--------------------------------------------------------------------------------
// <copyright file="ProductAssemblyInfo.cs" company="Gradient Slovakia">
//     Copyright (c) GRADIENT SLOVAKIA, spol. s r. o., All rights reserved.
// </copyright>
//--------------------------------------------------------------------------------

// Tento subor obsahuje spolocne atributy pre vsetky assembly v ramci produktu.
// Subor je pridavany do jednotlivych projektov v ramci solution pomocou Add Existing Item as Link.
using System.Reflection;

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
[assembly: AssemblyFileVersion("4.5.0.0")]

// ProductVersion - pocas buildu bude nastavene ako FileVersion + ProductTag. 
// Moze to byt lubovolny text - zadefinujeme vynimku pre CA2243 (bez toho by pocas TFS buildu by doslo ku generovanie warovania)
[assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2243:AttributeStringLiteralsShouldParseCorrectly", Justification = "AssemblyInformationalVersion does not need to be a parsable version")]
[assembly: AssemblyInformationalVersion("4.5.0.0")]

// Atributy, ktorych hodnoty nie su spravovane pomocou TFS build.
[assembly: AssemblyVersion("3.5.0.0")]
[assembly: AssemblyTrademark("")]
