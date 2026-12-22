namespace MOPS.SmartConcrete.Mailbox;

// Stările unui mesaj primit, de la sosire până la decizia agenților.
public static class InboundMessageStates
{
    public const string New = "Nou";
    public const string Processing = "InLucru";
    public const string Processed = "Procesat";      // toate modificările aplicate automat
    public const string Escalated = "Escaladat";     // cel puțin o modificare așteaptă dispecerul
    public const string Irrelevant = "Irelevant";    // nu afectează nicio comandă
    public const string Failed = "Eroare";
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
}

public static class OutboundMessageStates
{
    public const string Sent = "Trimis";     // livrat prin SMTP
    public const string Mock = "Mock";       // păstrat doar în aplicație (SMTP oprit sau indisponibil)
    public const string Failed = "Eroare";
}
