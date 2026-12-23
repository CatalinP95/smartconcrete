namespace MOPS.SmartConcrete.Mailbox;

// stările unui mesaj primit
public static class InboundMessageStates
{
    public const string New = "Nou";
    public const string Processing = "InLucru";
    public const string Processed = "Procesat";      // toate modificările aplicate automat
    public const string Escalated = "Escaladat";     // cel puțin o modificare așteaptă dispecerul
    public const string Irrelevant = "Irelevant";    // nu afectează nicio comandă
    public const string Failed = "Eroare";
    public const string Negotiating = "Negociere";   // așteptăm răspunsul clientului la alternative
}

// cine a scris
public static class InboundKinds
{
    public const string Client = "client";
    public const string Supplier = "furnizor";
}

public static class InboundChannels
{
    public const string Email = "email";
    public const string Sms = "sms";
    public const string Simulator = "simulator";
    public const string Manual = "manual";
}

public static class OutboundMessageKinds
{
    public const string ClientReply = "raspuns_client";
    public const string DispatcherAlert = "notificare_dispecer";
    public const string SupplierOrder = "comanda_furnizor";     // comandă de materiale trimisă furnizorului
    public const string ClientNotice = "notificare_client";     // înștiințare proactivă (eveniment extern)
}

public static class OutboundMessageStates
{
    public const string Sent = "Trimis";     // livrat prin SMTP
    public const string Mock = "Mock";       // păstrat doar în aplicație (SMTP oprit sau indisponibil)
    public const string Failed = "Eroare";
}
