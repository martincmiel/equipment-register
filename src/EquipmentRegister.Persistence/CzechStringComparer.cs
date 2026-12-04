using System.Globalization;

namespace EquipmentRegister.Persistence;

internal static class CzechStringComparer
{
    // Czech alphabetical order puts "Ch" after "H" and "Č" after "C". Ordinal order would put
    // "Chytré" before "Cisco" and every accented capital after "Z".
    public static readonly StringComparer IgnoreCase =
        StringComparer.Create(CultureInfo.GetCultureInfo("cs-CZ"), ignoreCase: true);
}
