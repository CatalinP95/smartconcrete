namespace MOPS.SmartConcrete.Supply;

// stările unei comenzi către furnizor
public static class SupplyOrderStates
{
    public const string Proposed = "Propusa";      // așteaptă aprobarea dispecerului
    public const string Sent = "Trimisa";          // emailul a plecat către furnizor
    public const string Confirmed = "Confirmata";  // furnizorul a confirmat termenul
    public const string Delayed = "Intarziata";    // furnizorul livrează mai târziu decât e nevoie
    public const string Rejected = "Respinsa";     // furnizorul nu poate livra sau dispecerul a renunțat
    public const string Delivered = "Livrata";     // materialul a intrat în stoc
}

public static class SupplyOutcomes
{
    public const string Confirmed = "confirmat";
    public const string Delayed = "intarziat";
    public const string Partial = "partial";
    public const string Rejected = "respins";
    public const string Unclear = "neclar";
}
