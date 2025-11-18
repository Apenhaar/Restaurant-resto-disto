-- ========================================
-- CLEANUP EERST (verwijder mislukte pogingen)
-- ========================================
DELETE FROM Reservatie WHERE KlantId = 'dummy-klant-123';
DELETE FROM AspNetUsers WHERE Id = 'dummy-klant-123';
PRINT 'Cleanup voltooid';
PRINT '';

-- ========================================
-- DUMMY DATA - COMPLETE VERSIE
-- ========================================

-- 1. LAND
IF NOT EXISTS (SELECT 1 FROM Land WHERE Id = 1)
BEGIN
    SET IDENTITY_INSERT Land ON;
    INSERT INTO Land (Id, Naam, Actief) 
    VALUES (1, 'België', 1);
    SET IDENTITY_INSERT Land OFF;
    PRINT '✓ Land aangemaakt';
END
ELSE
    PRINT '✓ Land bestaat al';

-- 2. STATUS
IF NOT EXISTS (SELECT 1 FROM Status WHERE Naam = 'In Behandeling')
BEGIN
    INSERT INTO Status (Naam, Actief) 
    VALUES ('In Behandeling', 1);
    PRINT '✓ Status "In Behandeling" aangemaakt';
END
ELSE
    PRINT '✓ Status bestaat al';

-- 3. DUMMY USER (MET Actief EN LandId)
IF NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE Id = 'dummy-klant-123')
BEGIN
    INSERT INTO AspNetUsers 
    (Id, UserName, NormalizedUserName, Email, NormalizedEmail, 
     EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, 
     PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount,
     Actief, LandId)  -- ✅ BEIDE TOEGEVOEGD
    VALUES 
    ('dummy-klant-123',
     'dummy@restaurant.be',
     'DUMMY@RESTAURANT.BE',
     'dummy@restaurant.be',
     'DUMMY@RESTAURANT.BE',
     1,
     'AQAAAAIAAYagAAAAEDummyPasswordHash1234567890ABCDEF==',
     NEWID(),
     NEWID(),
     0,
     0,
     1,
     0,
     1,  -- Actief = 1
     1); -- LandId = 1 (België)
    PRINT '✓ Dummy user aangemaakt (Id: dummy-klant-123)';
END
ELSE
    PRINT '✓ Dummy user bestaat al';

-- 4. DUMMY RESERVATIE
IF NOT EXISTS (SELECT 1 FROM Reservatie WHERE KlantId = 'dummy-klant-123')
BEGIN
    INSERT INTO Reservatie 
    (KlantId, Datum, AantalPersonen, TijdSlotId, Bestaald, IsAanwezig, EvaluatieAantalSterren)
    VALUES 
    ('dummy-klant-123',
     CAST(GETDATE() AS DATE),
     4,
     1,
     0,
     1,
     0);
    PRINT '✓ Dummy reservatie aangemaakt';
END
ELSE
    PRINT '✓ Dummy reservatie bestaat al';

-- ========================================
-- VERIFICATIE
-- ========================================
PRINT '';
PRINT '========================================';
PRINT 'RESULTAAT:';
PRINT '========================================';

SELECT 'Landen:' as Info; 
SELECT Id, Naam, Actief FROM Land;

PRINT '';
SELECT 'Statussen:' as Info; 
SELECT Id, Naam, Actief FROM Status;

PRINT '';
SELECT 'Users:' as Info; 
SELECT Id, UserName, Email, Actief, LandId FROM AspNetUsers WHERE Id = 'dummy-klant-123';

PRINT '';
SELECT 'Reservaties:' as Info; 
SELECT Id, KlantId, Datum, AantalPersonen, TijdSlotId, IsAanwezig 
FROM Reservatie 
WHERE KlantId = 'dummy-klant-123';

PRINT '';
PRINT '========================================';
PRINT '✓ KLAAR! Gebruik de Reservatie Id hierboven in je controller.';
PRINT '  HARDCODED_RESERVATIE_ID = [zie Id in tabel hierboven]';
PRINT '========================================';