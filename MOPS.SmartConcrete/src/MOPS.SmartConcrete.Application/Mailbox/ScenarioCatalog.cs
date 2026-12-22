using System;
using System.Collections.Generic;
using System.Linq;
using MOPS.SmartConcrete.Mailbox.Dtos;
using MOPS.SmartConcrete.OrderConstraints;
using MOPS.SmartConcrete.Orders;
using Volo.Abp;

namespace MOPS.SmartConcrete.Mailbox
{
    public sealed record ScenarioDraft(string FromName, string FromAddress, string Subject, string Body);

    // Simulatorul demo: emailuri realiste construite din comenzile deschise reale, ca să nu depindă de date fixe.
    public static class ScenarioCatalog
    {
        public static readonly List<ScenarioInfoDto> All = new()
        {
            new() { Key = "amanare", Title = "Amânare simplă", Description = "Clientul mută comanda cu o zi, la ora 9.", Expected = "Aplicată automat: expeditor cunoscut, comandă identificată, fără avertismente." },
            new() { Key = "doua_schimbari", Title = "Două schimbări, fără diacritice", Description = "Oră nouă și volum nou în același mesaj.", Expected = "Ambele aplicate automat dacă volumul se schimbă sub prag." },
            new() { Key = "restrictie", Title = "Restricție pe șantier", Description = "Nu se toarnă până la recepția armăturii.", Expected = "Aplicată automat ca restricție activă; comanda iese din planul executabil." },
            new() { Key = "confirmare", Title = "Rezolvarea restricției", Description = "Recepția s-a făcut, livrarea poate veni.", Expected = "Confirmarea închide restricția activă (necesită scenariul anterior)." },
            new() { Key = "anulare", Title = "Anulare", Description = "Clientul renunță la comandă.", Expected = "Escaladată: anulările trec întotdeauna pe la dispecer." },
            new() { Key = "ambiguitate", Title = "Ambiguitate", Description = "Client cu două comenzi la aceeași adresă, fără cod.", Expected = "Escaladată sau neidentificată: agenții nu ghicesc comanda." },
            new() { Key = "expeditor_necunoscut", Title = "Expeditor necunoscut", Description = "Un șef de șantier scrie de pe Gmail despre o comandă reală.", Expected = "Escaladată: expeditorul nu este un client cunoscut." },
            new() { Key = "irelevant", Title = "Mesaj irelevant", Description = "Mulțumiri pentru livrarea de ieri.", Expected = "Marcat irelevant, fără propuneri și fără răspuns." },
        };

        public static ScenarioDraft Build(string key, IReadOnlyCollection<Order> openOrders, IReadOnlyCollection<OrderConstraint> activeConstraints)
        {
            var orders = openOrders
                .Where(o => !string.IsNullOrWhiteSpace(o.OrderCode) && o.ClientListsFk != null)
                .OrderBy(o => o.Date).ThenBy(o => o.Time).ThenBy(o => o.OrderCode)
                .ToList();
            if (orders.Count == 0)
                throw new UserFriendlyException("Nu există comenzi deschise în următoarele 21 de zile. Rulați scriptul docs/demo_comenzi.sql sau creați o comandă.");

            Order Pick(int index) => orders[Math.Min(index, orders.Count - 1)];

            switch (key)
            {
                case "amanare":
                {
                    var o = Pick(0);
                    return From(o, $"Modificare programare {o.OrderCode}",
                        $"Bună ziua,\n\nVă rog să mutați comanda {o.OrderCode} cu o zi mai târziu, la ora 9.\n\nMulțumesc,\n{Client(o)}");
                }
                case "doua_schimbari":
                {
                    var o = Pick(1);
                    var hour = (o.Time ?? "07:00").Split(':')[0].TrimStart('0');
                    var volume = Math.Round(o.RequestVolume + 3, 0);
                    return From(o, $"{o.OrderCode}",
                        $"Va rog frumos {o.OrderCode} la ora 9 nu la {(hour == "" ? "0" : hour)}, si {volume:0} mc.\n\n{Client(o)}");
                }
                case "restrictie":
                {
                    var o = Pick(2);
                    return From(o, $"Turnare {o.OrderCode}",
                        $"La {o.OrderCode} nu turnați până nu se face recepția la armătură, vă sunăm noi.\n\n{Client(o)}");
                }
                case "confirmare":
                {
                    var codes = activeConstraints.Where(c => c.Type == OrderConstraintTypes.Restriction).Select(c => c.OrderCode).ToHashSet();
                    var o = orders.FirstOrDefault(x => codes.Contains(x.OrderCode))
                            ?? throw new UserFriendlyException("Nicio comandă nu are o restricție activă. Rulați întâi scenariul „Restricție pe șantier”.");
                    return From(o, $"Re: Turnare {o.OrderCode}",
                        $"Pentru {o.OrderCode}: s-a făcut recepția armăturii, puteți veni cum era stabilit.\n\n{Client(o)}");
                }
                case "anulare":
                {
                    var o = Pick(3);
                    return From(o, $"Anulare {o.OrderCode}", $"Anulăm {o.OrderCode}, nu mai turnăm săptămâna asta.\n\n{Client(o)}");
                }
                case "ambiguitate":
                {
                    var group = orders.GroupBy(o => o.ClientId).FirstOrDefault(g => g.Count() >= 2);
                    var o = group?.First() ?? Pick(0);
                    var address = o.AddressFk == null ? "șantier" : $"{o.AddressFk.Street} {o.AddressFk.No}".Trim();
                    return From(o, "Betonul de săptămâna asta",
                        $"{Client(o)} aici. Betonul pentru {address} îl mutăm pe luni.\n\n{Client(o)}");
                }
                case "expeditor_necunoscut":
                {
                    var o = Pick(0);
                    return new ScenarioDraft("Ion Popescu", "ion.popescu@gmail.com", $"Comanda {o.OrderCode}",
                        $"Bună ziua,\n\nVă rog mutați comanda {o.OrderCode} pe poimâine la 10.\n\nIon Popescu, șef de șantier");
                }
                case "irelevant":
                {
                    var o = Pick(0);
                    return From(o, "Mulțumiri", $"Mulțumim pentru livrarea de ieri, totul a fost în regulă!\n\n{Client(o)}");
                }
                default:
                    throw new UserFriendlyException($"Scenariu necunoscut: {key}");
            }

            ScenarioDraft From(Order o, string subject, string body)
            {
                var client = o.ClientListsFk!;
                var email = client.E_Mail;
                var shared = !string.IsNullOrWhiteSpace(email) &&
                             orders.Select(x => x.ClientListsFk).Where(c => c != null).Select(c => c.E_Mail)
                                 .Count(e => string.Equals(e, email, StringComparison.OrdinalIgnoreCase)) > 1;
                if (string.IsNullOrWhiteSpace(email) || shared)
                    email = $"office@{ClientMatcher.Normalize(client.NumeClient).Replace(' ', '-')}.ro";
                return new ScenarioDraft(client.NumeClient, email, subject, body);
            }

            static string Client(Order o) => o.ClientListsFk?.NumeClient ?? "Clientul";
        }
    }
}
