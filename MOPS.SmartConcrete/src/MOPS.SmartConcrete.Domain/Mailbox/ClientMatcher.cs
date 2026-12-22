using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using MOPS.SmartConcrete.Orders;

namespace MOPS.SmartConcrete.Mailbox;

// Potrivirea expeditorului cu un client: după adresa de email, după numele din antet sau după
// mențiunea din text. Logică pură, fără bază de date, ca să poată fi testată.
public static class ClientMatcher
{
    private static readonly HashSet<string> LegalSuffixes = new(StringComparer.Ordinal)
        { "srl", "sa", "srld", "pfa" };

    // „S.R.L.” sau „S.A.” -> „srl”, „sa”: literele izolate urmate de punct se lipesc.
    private static readonly Regex DottedAbbreviation = new(@"\b([a-z])\.", RegexOptions.Compiled);

    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;
        var decomposed = DottedAbbreviation.Replace(text.ToLowerInvariant(), "$1").Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
                continue;
            builder.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
        }
        var tokens = builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => !LegalSuffixes.Contains(t));
        return string.Join(' ', tokens);
    }

    public static bool SameEmail(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b) &&
        string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    // Numele din antetul „From” este clientul (egal sau îl conține în întregime).
    public static bool NameMatches(string? fromName, string? clientName)
    {
        var client = Normalize(clientName);
        var name = Normalize(fromName);
        if (client.Length < 3 || name.Length == 0)
            return false;
        return name == client || ContainsWords(name, client);
    }

    // Clientul este menționat în subiect sau în corpul mesajului (de obicei în semnătură).
    public static bool TextMentions(string? text, string? clientName)
    {
        var client = Normalize(clientName);
        if (client.Length < 3)
            return false;
        return ContainsWords(Normalize(text), client);
    }

    private static bool ContainsWords(string haystack, string needle) =>
        (" " + haystack + " ").Contains(" " + needle + " ", StringComparison.Ordinal);
}

public sealed record SenderResolution(Guid? ClientId, string? ClientName, List<string> OrderCodes, string How);

public static class SenderResolver
{
    // Candidații sunt doar clienții cu comenzi deschise în fereastra trimisă agenților.
    public static SenderResolution Resolve(string? fromAddress, string? fromName, string? subject, string? body,
        IReadOnlyCollection<Order> openOrders)
    {
        var clients = openOrders
            .Where(o => o.ClientListsFk != null)
            .GroupBy(o => o.ClientId)
            .Select(g => new { Id = g.Key, Client = g.First().ClientListsFk, Codes = g.Select(o => o.OrderCode).Where(c => c != null).Distinct().ToList() })
            .ToList();

        var byEmail = clients.Where(c => ClientMatcher.SameEmail(c.Client.E_Mail, fromAddress)).ToList();
        if (byEmail.Count == 1)
            return Found(byEmail[0].Id, byEmail[0].Client.NumeClient, byEmail[0].Codes, "adresa de email");

        var byName = clients.Where(c => ClientMatcher.NameMatches(fromName, c.Client.NumeClient)).ToList();
        if (byName.Count == 1)
            return Found(byName[0].Id, byName[0].Client.NumeClient, byName[0].Codes, "numele expeditorului");

        var text = (subject ?? string.Empty) + "\n" + (body ?? string.Empty);
        var byText = clients.Where(c => ClientMatcher.TextMentions(text, c.Client.NumeClient)).ToList();
        if (byText.Count == 1)
            return Found(byText[0].Id, byText[0].Client.NumeClient, byText[0].Codes, "mențiunea din mesaj");

        var ambiguous = byEmail.Count > 1 ? byEmail.Count : byName.Count > 1 ? byName.Count : byText.Count;
        return new SenderResolution(null, null, new List<string>(),
            ambiguous > 1 ? $"neidentificat: {ambiguous} clienți posibili" : "neidentificat");
    }

    private static SenderResolution Found(Guid? id, string name, List<string> codes, string how) =>
        new(id, name, codes, how);
}
