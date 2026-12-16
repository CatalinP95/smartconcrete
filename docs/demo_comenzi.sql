/* =====================================================================
   Comenzile de demo pentru „Mesaje clienți” (vezi docs/Scenariu_demo.md)

   Rulare: SSMS pe localhost\MSSQLSERVERDEV, baza SmartConcrete,
           DUPĂ aplicarea migrării AddOrderConstraints.
   Se poate rula de mai multe ori: șterge întâi comenzile DEMO-* și tot ce
   ține de ele (constrângeri, stații, livrări), apoi le creează din nou.
   Rulați-l din nou înainte de prezentare, ca să plecați de la zero.

   Creează:
     DEMO-A   Beta Construct      ziua + 3  10:30  36 mc   (pasul 1)
     DEMO-B   Gama Instal         ziua + 5  07:00  42 mc   (pasul 2)
     DEMO-C   Delta Imobiliare    ziua + 4  09:00  60 mc   (pasul 3)
     DEMO-D1  Alfa Residence      ziua + 3  08:30  30 mc   (pasul 4)
     DEMO-D2  Alfa Residence      ziua + 6  08:30  30 mc   (pasul 4, aceeași adresă)
   ===================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;

-- Ziua prezentării. Implicit azi; pentru repetiție puneți data reală, de ex. '2026-12-08'.
DECLARE @Ziua date = CAST(GETDATE() AS date);

-- ---------------------------------------------------------------------
-- Verificări: fără acestea demo-ul nu merge
-- ---------------------------------------------------------------------
IF OBJECT_ID('dbo.OrderConstraint') IS NULL
    THROW 50001, 'Lipsește tabela OrderConstraint: aplicați întâi migrarea AddOrderConstraints.', 1;

DECLARE @StatusId uniqueidentifier =
    (SELECT TOP 1 s.Id FROM dbo.Status s JOIN dbo.StatusTypes t ON t.Id = s.StatusTypeId
     WHERE t.Code = 'OR' AND s.Code = 'PA');
IF @StatusId IS NULL
    SET @StatusId = (SELECT TOP 1 s.Id FROM dbo.Status s JOIN dbo.StatusTypes t ON t.Id = s.StatusTypeId
                     WHERE t.Code = 'OR' AND s.Code = 'ED');
IF @StatusId IS NULL
    THROW 50002, 'Nu există status de comandă PA sau ED (tip OR).', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.Status s JOIN dbo.StatusTypes t ON t.Id = s.StatusTypeId
               WHERE t.Code = 'OR' AND s.Code = 'AN')
    PRINT 'ATENȚIE: lipsește statusul AN (anulat, tip OR). „Aplică” pe o anulare va da eroare.';

DECLARE @ProductId uniqueidentifier = (SELECT TOP 1 Id FROM dbo.Products ORDER BY Name);
IF @ProductId IS NULL
    THROW 50003, 'Nu există niciun produs (rețetă) în tabela Products.', 1;

DECLARE @StationId uniqueidentifier = (SELECT TOP 1 Id FROM dbo.Stations ORDER BY CreationTime);

BEGIN TRANSACTION;

-- ---------------------------------------------------------------------
-- 1. Curățenie: comenzile DEMO-* de la rulări anterioare
-- ---------------------------------------------------------------------
DECLARE @Vechi TABLE (Id uniqueidentifier PRIMARY KEY);
INSERT INTO @Vechi SELECT Id FROM dbo.[Order] WHERE OrderCode LIKE 'DEMO-%';

DELETE FROM dbo.OrderConstraint WHERE OrderId IN (SELECT Id FROM @Vechi) OR OrderCode LIKE 'DEMO-%';
-- Propunerile fără comandă identificată, rămase din teste pe mesajele de demo (nu au OrderId, deci nu intră mai sus).
DELETE FROM dbo.OrderConstraint
WHERE OrderId IS NULL
  AND (SourceMessage LIKE '%DEMO-%' OR SourceMessage LIKE '%Alfa Residence%' OR SourceMessage LIKE '%Fabricii 12%');
DELETE FROM dbo.OrderXStation   WHERE OrderId IN (SELECT Id FROM @Vechi);
DELETE FROM dbo.Delivery        WHERE OrderId IN (SELECT Id FROM @Vechi);
DELETE FROM dbo.[Order]         WHERE Id IN (SELECT Id FROM @Vechi);

-- ---------------------------------------------------------------------
-- 2. Clienți și adrese de demo (create o singură dată, apoi refolosite)
-- ---------------------------------------------------------------------
DECLARE @Clienti TABLE (Cheie varchar(2), Nume nvarchar(100), Telefon nvarchar(20),
                        Strada nvarchar(100), Nr nvarchar(10));
INSERT INTO @Clienti VALUES
    ('A', N'Beta Construct',   N'0721000001', N'Str. Morilor',      N'7'),
    ('B', N'Gama Instal',      N'0721000002', N'Bd. Industriilor',  N'45'),
    ('C', N'Delta Imobiliare', N'0721000003', N'Str. Lalelelor',    N'3'),
    ('D', N'Alfa Residence',   N'0721000004', N'Str. Fabricii',     N'12');

-- LastName și FirstName sunt NOT NULL în baza de date, deși sunt opționale în entitate.
INSERT INTO dbo.ClientLists (Id, NumeClient, LastName, FirstName, E_Mail, Telefon, CodFiscal_CI, NrInreg_CNP,
                             ExtraProperties, ConcurrencyStamp, CreationTime)
SELECT NEWID(), c.Nume, N'Demo', N'Client', N'demo@example.com', c.Telefon, N'RO0000000', N'J00/000/2026',
       N'{}', REPLACE(LOWER(CONVERT(nvarchar(36), NEWID())), '-', ''), SYSDATETIME()
FROM @Clienti c
WHERE NOT EXISTS (SELECT 1 FROM dbo.ClientLists x WHERE x.NumeClient = c.Nume);

INSERT INTO dbo.Addresses (Id, Country, Street, No, AdditionalInfo, ClientListId,
                           ExtraProperties, ConcurrencyStamp, CreationTime)
SELECT NEWID(), N'România', c.Strada, c.Nr, N'demo', cl.Id,
       N'{}', REPLACE(LOWER(CONVERT(nvarchar(36), NEWID())), '-', ''), SYSDATETIME()
FROM @Clienti c
CROSS APPLY (SELECT TOP 1 Id FROM dbo.ClientLists WHERE NumeClient = c.Nume ORDER BY CreationTime) cl
WHERE NOT EXISTS (SELECT 1 FROM dbo.Addresses a
                  WHERE a.ClientListId = cl.Id AND a.Street = c.Strada AND a.No = c.Nr);

-- ---------------------------------------------------------------------
-- 3. Comenzile
-- ---------------------------------------------------------------------
DECLARE @Comenzi TABLE (Id uniqueidentifier, Cod nvarchar(20), Cheie varchar(2),
                        Zile int, Ora nvarchar(5), Volum decimal(18,2));
INSERT INTO @Comenzi VALUES
    (NEWID(), N'DEMO-A',  'A', 3, N'10:30', 36),
    (NEWID(), N'DEMO-B',  'B', 5, N'07:00', 42),
    (NEWID(), N'DEMO-C',  'C', 4, N'09:00', 60),
    (NEWID(), N'DEMO-D1', 'D', 3, N'08:30', 30),
    (NEWID(), N'DEMO-D2', 'D', 6, N'08:30', 30);

INSERT INTO dbo.[Order] (Id, [Date], [Time], OrderCode, RequestVolume, DeliveredVolume,
                         Phone, ContactPerson, Restrictions, ClientId, AddressId, ProductId,
                         StatusId, Obs, IsExported, ExtraProperties, ConcurrencyStamp, CreationTime)
SELECT o.Id,
       CAST(DATEADD(day, o.Zile, @Ziua) AS datetime2),
       o.Ora, o.Cod, o.Volum, 0,
       c.Telefon, N'Persoană contact demo', NULL,
       cl.Id, ad.Id, @ProductId, @StatusId,
       N'Comandă de demo (docs/demo_comenzi.sql)', 0,
       N'{}', REPLACE(LOWER(CONVERT(nvarchar(36), NEWID())), '-', ''), SYSDATETIME()
FROM @Comenzi o
JOIN @Clienti c ON c.Cheie = o.Cheie
CROSS APPLY (SELECT TOP 1 Id FROM dbo.ClientLists WHERE NumeClient = c.Nume ORDER BY CreationTime) cl
CROSS APPLY (SELECT TOP 1 Id FROM dbo.Addresses
             WHERE ClientListId = cl.Id AND Street = c.Strada AND No = c.Nr ORDER BY CreationTime) ad;

-- Alocare pe stație, ca în comenzile create din aplicație (dacă există o stație).
IF @StationId IS NOT NULL
    INSERT INTO dbo.OrderXStation (Id, OrderId, StationId, Qtty,
                                   ExtraProperties, ConcurrencyStamp, CreationTime)
    SELECT NEWID(), o.Id, @StationId, o.Volum,
           N'{}', REPLACE(LOWER(CONVERT(nvarchar(36), NEWID())), '-', ''), SYSDATETIME()
    FROM @Comenzi o;

COMMIT TRANSACTION;

-- ---------------------------------------------------------------------
-- 4. Rezultat: ce s-a creat și mesajele de demo cu codurile reale
-- ---------------------------------------------------------------------
SELECT o.OrderCode, cl.NumeClient AS Client, a.Street + N' ' + a.No AS Adresa,
       CONVERT(char(10), o.[Date], 23) AS Data,
       DATENAME(weekday, o.[Date]) AS Zi, o.[Time] AS Ora, o.RequestVolume AS Volum,
       s.Code AS Status
FROM dbo.[Order] o
JOIN dbo.ClientLists cl ON cl.Id = o.ClientId
JOIN dbo.Addresses a    ON a.Id = o.AddressId
JOIN dbo.Status s       ON s.Id = o.StatusId
WHERE o.OrderCode LIKE 'DEMO-%'
ORDER BY o.OrderCode;

SELECT Pas, Mesaj FROM (VALUES
    (N'1',  N'Bună ziua, vă rog să mutați comanda DEMO-A cu o zi mai târziu, la ora 9.'),
    (N'2',  N'Va rog frumos DEMO-B la ora 9 nu la 7, si 45 mc.'),
    (N'3a', N'La DEMO-C nu turnați până nu se face recepția la armătură, vă sunăm noi.'),
    (N'3b', N'Pentru DEMO-C: s-a făcut recepția armăturii, puteți veni cum era stabilit.'),
    (N'4',  N'Alfa Residence aici. Betonul pentru Str. Fabricii 12 îl mutăm pe luni.')
) m(Pas, Mesaj);
