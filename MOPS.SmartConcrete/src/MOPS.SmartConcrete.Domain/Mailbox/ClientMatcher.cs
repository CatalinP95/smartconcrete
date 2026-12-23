using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using MOPS.SmartConcrete.Orders;

namespace MOPS.SmartConcrete.Mailbox;

// potrivirea expeditorului cu un client: email, nume din From, mențiune în text
public static class ClientMatcher
{
    private static readonly HashSet<string> LegalSuffixes = new(StringComparer.Ordinal)
        { "srl", "sa", "srld", "pfa" };

    // „S.R.L.” -> „srl”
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

    // numele din From
    public static bool NameMatches(string? fromName, string? clientName)
    {
        var client = Normalize(clientName);
        var name = Normalize(fromName);
        if (client.Length < 3 || name.Length == 0)
            return false;
        return name == client || ContainsWords(name, client);
    }

    // clientul e menționat în subiect / corp (semnătură)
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
    // doar clienții cu comenzi deschise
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

public sealed record SupplierResolution(Guid MaterialStockId, string SupplierName, string SupplierEmail, string How);

// furnizorii: după adresă sau după numele din stocuri
public static class SupplierResolver
{
    public static SupplierResolution? Resolve(string? fromAddress, string? fromName,
        IReadOnlyCollection<MOPS.SmartConcrete.Supply.MaterialStock> stocks)
    {
        var suppliers = stocks
            .Where(s => !string.IsNullOrWhiteSpace(s.SupplierEmail) || !string.IsNullOrWhiteSpace(s.SupplierName))
            .ToList();
        var byEmail = suppliers.FirstOrDefault(s => ClientMatcher.SameEmail(s.SupplierEmail, fromAddress));
        if (byEmail != null)
            return new SupplierResolution(byEmail.Id, byEmail.SupplierName ?? byEmail.SupplierEmail!, byEmail.SupplierEmail ?? "", "adresa de email");
        var byName = suppliers.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s.SupplierName) && ClientMatcher.NameMatches(fromName, s.SupplierName));
        if (byName != null)
            return new SupplierResolution(byName.Id, byName.SupplierName!, byName.SupplierEmail ?? "", "numele expeditorului");
        return null;
    }
}
