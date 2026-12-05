-- =============================================================================
-- Festékbolt Raktárkezelő Rendszer – Adatbázis inicializáló szkript (Refaktor 1)
-- Tartalom:
--   1. Táblák és kényszerek (dbo.Gyartok, dbo.FestekTermekek – 1:N kapcsolat)
--   2. Kezdő mintadatok (5 gyártó, 10 festéktermék, 142 db összkészlet)
--   3. Adatbázis-nézetek (dbo.vw_OsszesAdat, dbo.vw_TermekekGyartoval)
--   4. Tárolt eljárások (15 db – teljes CRUD, keresés, rendezés, atomi készlet)
-- =============================================================================

-- Meglévő tárolt eljárások, nézetek és táblák biztonságos törlése újrafuttatásnál
DROP PROCEDURE IF EXISTS dbo.sp_TermekKeszletModosit;
DROP PROCEDURE IF EXISTS dbo.sp_TermekTorol;
DROP PROCEDURE IF EXISTS dbo.sp_TermekModosit;
DROP PROCEDURE IF EXISTS dbo.sp_TermekHozzaad;
DROP PROCEDURE IF EXISTS dbo.sp_TermekKeres;
DROP PROCEDURE IF EXISTS dbo.sp_TermekTipusokLekerdez;
DROP PROCEDURE IF EXISTS dbo.sp_TermekekGyartovalLekerdez;
DROP PROCEDURE IF EXISTS dbo.sp_TermekekLekerdez;
DROP PROCEDURE IF EXISTS dbo.sp_GyartoTorol;
DROP PROCEDURE IF EXISTS dbo.sp_GyartoKapcsolodoTermekekSzama;
DROP PROCEDURE IF EXISTS dbo.sp_GyartoModosit;
DROP PROCEDURE IF EXISTS dbo.sp_GyartoHozzaad;
DROP PROCEDURE IF EXISTS dbo.sp_GyartoKeres;
DROP PROCEDURE IF EXISTS dbo.sp_GyartokLekerdez;
DROP PROCEDURE IF EXISTS dbo.sp_OsszesAdatLekerdez;
GO

DROP VIEW IF EXISTS dbo.vw_TermekekGyartoval;
DROP VIEW IF EXISTS dbo.vw_OsszesAdat;
GO

DROP TABLE IF EXISTS dbo.FestekTermekek;
DROP TABLE IF EXISTS dbo.Gyartok;
GO

-- =============================================================================
-- 1. TÁBLÁK LÉTREHOZÁSA
-- =============================================================================

CREATE TABLE dbo.Gyartok (
    GyartoId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Gyartok PRIMARY KEY,
    Nev             NVARCHAR(100)     NOT NULL CONSTRAINT UQ_Gyartok_Nev UNIQUE,
    Orszag          NVARCHAR(60)      NOT NULL,
    Kapcsolattarto  NVARCHAR(100)     NULL,
    Telefonszam     NVARCHAR(30)      NOT NULL,
    Email           NVARCHAR(120)     NULL
);
GO

CREATE TABLE dbo.FestekTermekek (
    TermekId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FestekTermekek PRIMARY KEY,
    GyartoId        INT               NOT NULL CONSTRAINT FK_FestekTermekek_Gyartok
                                      FOREIGN KEY REFERENCES dbo.Gyartok(GyartoId)
                                      ON DELETE NO ACTION
                                      ON UPDATE CASCADE,
    Cikkszam        NVARCHAR(30)      NOT NULL CONSTRAINT UQ_FestekTermekek_Cikkszam UNIQUE,
    TermekNev       NVARCHAR(120)     NOT NULL,
    TermekTipus     NVARCHAR(50)      NOT NULL,
    Szin            NVARCHAR(50)      NOT NULL,
    KiszerelesLiter DECIMAL(6,2)      NOT NULL CONSTRAINT CK_FestekTermekek_Kiszereles CHECK (KiszerelesLiter > 0),
    BeszerzesiAr    DECIMAL(10,2)     NOT NULL CONSTRAINT CK_FestekTermekek_BeszerzesiAr CHECK (BeszerzesiAr > 0),
    NettoAr         DECIMAL(10,2)     NOT NULL CONSTRAINT CK_FestekTermekek_NettoAr CHECK (NettoAr > 0),
    BruttoAr        DECIMAL(10,2)     NOT NULL,
    CONSTRAINT CK_FestekTermekek_BruttoAr CHECK (BruttoAr > 0 AND BruttoAr >= NettoAr),
    RaktarKeszletDb INT               NOT NULL CONSTRAINT CK_FestekTermekek_Keszlet CHECK (RaktarKeszletDb >= 0)
);
GO

CREATE INDEX IX_FestekTermekek_GyartoId ON dbo.FestekTermekek (GyartoId);
GO

-- =============================================================================
-- 2. KEZDŐ MINTADATOK BESZÚRÁSA (5 GYÁRTÓ + 10 FESTÉKTERMÉK)
-- =============================================================================

INSERT INTO dbo.Gyartok (Nev, Orszag, Kapcsolattarto, Telefonszam, Email)
VALUES
    (N'Poli-Farbe Kft.',           N'Magyarország', N'Kovács Béla',   N'+36 79 540 100',   N'info@polifarbe.hu'),
    (N'Trilak Festékgyártó Kft.',  N'Magyarország', N'Fűzfa Szilvia', N'+36 1 289 0100',   N'vevoszolgalat@trilak.hu'),
    (N'AkzoNobel (Dulux)',         N'Hollandia',    N'Bőszén Gábor',  N'+36 1 437 9800',   N'info@dulux.hu'),
    (N'Caparol GmbH',              N'Németország',  NULL,             N'+49 6154 710',     NULL),
    (N'Tikkurila Oyj',             N'Finnország',   N'Nagy Örs',      N'+358 20 191 2000', N'export@tikkurila.com');
GO

INSERT INTO dbo.FestekTermekek
    (GyartoId, Cikkszam, TermekNev, TermekTipus, Szin, KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb)
VALUES
    (1, N'PF-BF-001', N'Platinum Matt Latex', N'Beltéri falfesték', N'Hófehér', 5.00, 8500.00, 11200.00, 14224.00, 25),
    (1, N'PF-HF-002', N'Inntaler Homlokzatfesték', N'Homlokzatfesték', N'Homokszín', 10.00, 14500.00, 18900.00, 24003.00, 16),
    (1, N'PF-AL-003', N'Poli-Farbe Mélyalapozó', N'Alapozó', N'Áttetsző', 5.00, 3200.00, 4490.00, 5702.30, 22),
    (2, N'TR-BF-004', N'Héra Belső Falfesték', N'Beltéri falfesték', N'Hófehér', 10.00, 7800.00, 10490.00, 13322.30, 18),
    (2, N'TR-ZM-005', N'Trinát Selyemfényű Zománc', N'Zománcfesték', N'Tűzpiros', 0.75, 2600.00, 3690.00, 4686.30, 9),
    (2, N'TR-LZ-006', N'Lazurán Vékonylazúr', N'Lazúr', N'Sötét dió', 2.50, 4900.00, 6790.00, 8623.30, 0),
    (3, N'DL-BF-007', N'Nagyvilág Színei', N'Beltéri falfesték', N'Antracit', 2.50, 6200.00, 8490.00, 10782.30, 12),
    (3, N'DL-ZM-008', N'Dulux Fűtőtest Zománc', N'Zománcfesték', N'Hófehér', 0.75, 3100.00, 4290.00, 5448.30, 14),
    (4, N'CP-HF-009', N'Caparol Amphibolin', N'Homlokzatfesték', N'Hófehér', 10.00, 22000.00, 28900.00, 36703.00, 11),
    (4, N'CP-AL-010', N'Caparol Haftprimer', N'Alapozó', N'Világosszürke', 5.00, 8900.00, 11900.00, 15113.00, 15);
GO

-- =============================================================================
-- 3. ADATBÁZIS-NÉZETEK (VIEWS)
-- =============================================================================

CREATE VIEW dbo.vw_OsszesAdat
AS
SELECT
    g.GyartoId,
    g.Nev AS GyartoNev,
    g.Orszag,
    g.Kapcsolattarto,
    g.Telefonszam,
    g.Email,
    t.TermekId,
    t.Cikkszam,
    t.TermekNev,
    t.TermekTipus,
    t.Szin,
    t.KiszerelesLiter,
    t.BeszerzesiAr,
    t.NettoAr,
    t.BruttoAr,
    t.RaktarKeszletDb
FROM dbo.Gyartok g
LEFT JOIN dbo.FestekTermekek t ON g.GyartoId = t.GyartoId;
GO

CREATE VIEW dbo.vw_TermekekGyartoval
AS
SELECT
    t.TermekId,
    t.GyartoId,
    g.Nev AS GyartoNev,
    t.Cikkszam,
    t.TermekNev,
    t.TermekTipus,
    t.Szin,
    t.KiszerelesLiter,
    t.BeszerzesiAr,
    t.NettoAr,
    t.BruttoAr,
    t.RaktarKeszletDb
FROM dbo.FestekTermekek t
INNER JOIN dbo.Gyartok g ON t.GyartoId = g.GyartoId;
GO

-- =============================================================================
-- 4. TÁROLT ELJÁRÁSOK (STORED PROCEDURES)
-- =============================================================================

-- 4.1. Egyesített főablak-lista lekérdezése paraméterezett, SQL-oldali rendezéssel
--      (A termék nélküli LEFT JOIN sorok rendezéskor mindig a lista végén maradnak.)
CREATE PROCEDURE dbo.sp_OsszesAdatLekerdez
    @RendezesiMod NVARCHAR(30) = N'Alapertelmezett'
AS
BEGIN
    SET NOCOUNT ON;

    IF @RendezesiMod = N'TermekNevNovekvo'
    BEGIN
        SELECT
            GyartoId, GyartoNev, Orszag, Kapcsolattarto, Telefonszam, Email,
            TermekId, Cikkszam, TermekNev, TermekTipus, Szin,
            KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb
        FROM dbo.vw_OsszesAdat
        ORDER BY
            CASE WHEN TermekId IS NULL THEN 1 ELSE 0 END ASC,
            TermekNev COLLATE Hungarian_CI_AI ASC,
            GyartoNev COLLATE Hungarian_CI_AI ASC;
    END
    ELSE IF @RendezesiMod = N'TermekNevCsokkeno'
    BEGIN
        SELECT
            GyartoId, GyartoNev, Orszag, Kapcsolattarto, Telefonszam, Email,
            TermekId, Cikkszam, TermekNev, TermekTipus, Szin,
            KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb
        FROM dbo.vw_OsszesAdat
        ORDER BY
            CASE WHEN TermekId IS NULL THEN 1 ELSE 0 END ASC,
            TermekNev COLLATE Hungarian_CI_AI DESC,
            GyartoNev COLLATE Hungarian_CI_AI ASC;
    END
    ELSE IF @RendezesiMod = N'BruttoArNovekvo'
    BEGIN
        SELECT
            GyartoId, GyartoNev, Orszag, Kapcsolattarto, Telefonszam, Email,
            TermekId, Cikkszam, TermekNev, TermekTipus, Szin,
            KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb
        FROM dbo.vw_OsszesAdat
        ORDER BY
            CASE WHEN TermekId IS NULL THEN 1 ELSE 0 END ASC,
            BruttoAr ASC,
            TermekNev COLLATE Hungarian_CI_AI ASC;
    END
    ELSE IF @RendezesiMod = N'BruttoArCsokkeno'
    BEGIN
        SELECT
            GyartoId, GyartoNev, Orszag, Kapcsolattarto, Telefonszam, Email,
            TermekId, Cikkszam, TermekNev, TermekTipus, Szin,
            KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb
        FROM dbo.vw_OsszesAdat
        ORDER BY
            CASE WHEN TermekId IS NULL THEN 1 ELSE 0 END ASC,
            BruttoAr DESC,
            TermekNev COLLATE Hungarian_CI_AI ASC;
    END
    ELSE
    BEGIN
        SELECT
            GyartoId, GyartoNev, Orszag, Kapcsolattarto, Telefonszam, Email,
            TermekId, Cikkszam, TermekNev, TermekTipus, Szin,
            KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb
        FROM dbo.vw_OsszesAdat
        ORDER BY GyartoId ASC, TermekId ASC;
    END
END
GO

-- 4.2. Gyártók teljes listája (magyar ábécérendben)
CREATE PROCEDURE dbo.sp_GyartokLekerdez
AS
BEGIN
    SET NOCOUNT ON;

    SELECT GyartoId, Nev, Orszag, Kapcsolattarto, Telefonszam, Email
    FROM dbo.Gyartok
    ORDER BY Nev COLLATE Hungarian_CI_AI;
END
GO

-- 4.3. Gyártók 4 mezős, NULL-biztos, ékezetmentes kombinált ÉS keresése
CREATE PROCEDURE dbo.sp_GyartoKeres
    @Nev            NVARCHAR(250) = NULL,
    @Orszag         NVARCHAR(250) = NULL,
    @Kapcsolattarto NVARCHAR(250) = NULL,
    @Email          NVARCHAR(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT GyartoId, Nev, Orszag, Kapcsolattarto, Telefonszam, Email
    FROM dbo.Gyartok
    WHERE (@Nev IS NULL OR Nev COLLATE Latin1_General_100_CI_AI LIKE @Nev ESCAPE '\')
      AND (@Orszag IS NULL OR Orszag COLLATE Latin1_General_100_CI_AI LIKE @Orszag ESCAPE '\')
      AND (@Kapcsolattarto IS NULL OR Kapcsolattarto COLLATE Latin1_General_100_CI_AI LIKE @Kapcsolattarto ESCAPE '\')
      AND (@Email IS NULL OR Email COLLATE Latin1_General_100_CI_AI LIKE @Email ESCAPE '\')
    ORDER BY Nev COLLATE Hungarian_CI_AI;
END
GO

-- 4.4. Új gyártó felvitele
CREATE PROCEDURE dbo.sp_GyartoHozzaad
    @Nev            NVARCHAR(100),
    @Orszag         NVARCHAR(60),
    @Kapcsolattarto NVARCHAR(100) = NULL,
    @Telefonszam    NVARCHAR(30),
    @Email          NVARCHAR(120) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Gyartok (Nev, Orszag, Kapcsolattarto, Telefonszam, Email)
    OUTPUT INSERTED.GyartoId
    VALUES (@Nev, @Orszag, @Kapcsolattarto, @Telefonszam, @Email);
END
GO

-- 4.5. Meglévő gyártó módosítása (SET NOCOUNT OFF, hogy ExecuteNonQuery az érintett sorokat adja vissza)
CREATE PROCEDURE dbo.sp_GyartoModosit
    @GyartoId       INT,
    @Nev            NVARCHAR(100),
    @Orszag         NVARCHAR(60),
    @Kapcsolattarto NVARCHAR(100) = NULL,
    @Telefonszam    NVARCHAR(30),
    @Email          NVARCHAR(120) = NULL
AS
BEGIN
    SET NOCOUNT OFF;

    UPDATE dbo.Gyartok
    SET Nev            = @Nev,
        Orszag         = @Orszag,
        Kapcsolattarto = @Kapcsolattarto,
        Telefonszam    = @Telefonszam,
        Email          = @Email
    WHERE GyartoId = @GyartoId;
END
GO

-- 4.6. Gyártóhoz tartozó termékek darabszáma
CREATE PROCEDURE dbo.sp_GyartoKapcsolodoTermekekSzama
    @GyartoId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT(*) AS TermekDb
    FROM dbo.FestekTermekek
    WHERE GyartoId = @GyartoId;
END
GO

-- 4.7. Gyártó törlése (SET NOCOUNT OFF)
CREATE PROCEDURE dbo.sp_GyartoTorol
    @GyartoId INT
AS
BEGIN
    SET NOCOUNT OFF;

    DELETE FROM dbo.Gyartok
    WHERE GyartoId = @GyartoId;
END
GO

-- 4.8. Festéktermékek alaptábla lekérdezése (DataSet feltöltéséhez)
CREATE PROCEDURE dbo.sp_TermekekLekerdez
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        TermekId, GyartoId, Cikkszam, TermekNev, TermekTipus,
        Szin, KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb
    FROM dbo.FestekTermekek
    ORDER BY TermekId;
END
GO

-- 4.9. Festéktermékek lekérdezése gyártónévvel (vw_TermekekGyartoval nézetből)
CREATE PROCEDURE dbo.sp_TermekekGyartovalLekerdez
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        TermekId, GyartoId, GyartoNev, Cikkszam, TermekNev, TermekTipus,
        Szin, KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb
    FROM dbo.vw_TermekekGyartoval
    ORDER BY GyartoNev COLLATE Hungarian_CI_AI, TermekNev COLLATE Hungarian_CI_AI;
END
GO

-- 4.10. Egyedi terméktípusok lekérdezése a dinamikus ComboBox-hoz
CREATE PROCEDURE dbo.sp_TermekTipusokLekerdez
AS
BEGIN
    SET NOCOUNT ON;

    SELECT DISTINCT TermekTipus
    FROM dbo.FestekTermekek
    WHERE TermekTipus IS NOT NULL
    ORDER BY TermekTipus;
END
GO

-- 4.11. Festéktermékek 3 mezős, ékezetmentes kombinált ÉS keresése
CREATE PROCEDURE dbo.sp_TermekKeres
    @TermekNev   NVARCHAR(250) = NULL,
    @TermekTipus NVARCHAR(250) = NULL,
    @Szin        NVARCHAR(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        TermekId, GyartoId, GyartoNev, Cikkszam, TermekNev, TermekTipus,
        Szin, KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb
    FROM dbo.vw_TermekekGyartoval
    WHERE (@TermekNev IS NULL OR TermekNev COLLATE Latin1_General_100_CI_AI LIKE @TermekNev ESCAPE '\')
      AND (@TermekTipus IS NULL OR TermekTipus COLLATE Latin1_General_100_CI_AI LIKE @TermekTipus ESCAPE '\')
      AND (@Szin IS NULL OR Szin COLLATE Latin1_General_100_CI_AI LIKE @Szin ESCAPE '\')
    ORDER BY GyartoNev COLLATE Hungarian_CI_AI, TermekNev COLLATE Hungarian_CI_AI;
END
GO

-- 4.12. Új festéktermék felvitele
CREATE PROCEDURE dbo.sp_TermekHozzaad
    @GyartoId        INT,
    @Cikkszam        NVARCHAR(30),
    @TermekNev       NVARCHAR(120),
    @TermekTipus     NVARCHAR(50),
    @Szin            NVARCHAR(50),
    @KiszerelesLiter DECIMAL(6,2),
    @BeszerzesiAr    DECIMAL(10,2),
    @NettoAr         DECIMAL(10,2),
    @BruttoAr        DECIMAL(10,2),
    @RaktarKeszletDb INT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.FestekTermekek
        (GyartoId, Cikkszam, TermekNev, TermekTipus, Szin, KiszerelesLiter, BeszerzesiAr, NettoAr, BruttoAr, RaktarKeszletDb)
    OUTPUT INSERTED.TermekId
    VALUES
        (@GyartoId, @Cikkszam, @TermekNev, @TermekTipus, @Szin, @KiszerelesLiter, @BeszerzesiAr, @NettoAr, @BruttoAr, @RaktarKeszletDb);
END
GO

-- 4.13. Meglévő festéktermék módosítása (SET NOCOUNT OFF)
CREATE PROCEDURE dbo.sp_TermekModosit
    @TermekId        INT,
    @GyartoId        INT,
    @Cikkszam        NVARCHAR(30),
    @TermekNev       NVARCHAR(120),
    @TermekTipus     NVARCHAR(50),
    @Szin            NVARCHAR(50),
    @KiszerelesLiter DECIMAL(6,2),
    @BeszerzesiAr    DECIMAL(10,2),
    @NettoAr         DECIMAL(10,2),
    @BruttoAr        DECIMAL(10,2),
    @RaktarKeszletDb INT
AS
BEGIN
    SET NOCOUNT OFF;

    UPDATE dbo.FestekTermekek
    SET GyartoId        = @GyartoId,
        Cikkszam        = @Cikkszam,
        TermekNev       = @TermekNev,
        TermekTipus     = @TermekTipus,
        Szin            = @Szin,
        KiszerelesLiter = @KiszerelesLiter,
        BeszerzesiAr    = @BeszerzesiAr,
        NettoAr         = @NettoAr,
        BruttoAr        = @BruttoAr,
        RaktarKeszletDb = @RaktarKeszletDb
    WHERE TermekId = @TermekId;
END
GO

-- 4.14. Festéktermék törlése (SET NOCOUNT OFF)
CREATE PROCEDURE dbo.sp_TermekTorol
    @TermekId INT
AS
BEGIN
    SET NOCOUNT OFF;

    DELETE FROM dbo.FestekTermekek
    WHERE TermekId = @TermekId;
END
GO

-- 4.15. Atomi raktárkészlet-módosítás (+/- gombokhoz)
--       Visszatérés: >= 0 az új készlet; -1 ha negatívba menne; -2 ha a termék nem található
CREATE PROCEDURE dbo.sp_TermekKeszletModosit
    @TermekId INT,
    @Delta    INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.FestekTermekek WHERE TermekId = @TermekId)
    BEGIN
        SELECT CAST(-2 AS INT) AS UjKeszlet;
        RETURN;
    END

    DECLARE @Eredmeny TABLE (UjKeszlet INT);

    UPDATE dbo.FestekTermekek
    SET RaktarKeszletDb = RaktarKeszletDb + @Delta
    OUTPUT INSERTED.RaktarKeszletDb INTO @Eredmeny(UjKeszlet)
    WHERE TermekId = @TermekId
      AND RaktarKeszletDb + @Delta >= 0;

    IF EXISTS (SELECT 1 FROM @Eredmeny)
        SELECT UjKeszlet FROM @Eredmeny;
    ELSE
        SELECT CAST(-1 AS INT) AS UjKeszlet;
END
GO
