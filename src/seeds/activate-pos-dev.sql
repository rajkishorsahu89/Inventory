-- Activate POS module for the acme dev organisation
-- Run this once after applying the POS migration:
--   dotnet ef database update --project ERP.Modules.Pos.Infrastructure --startup-project ERP.Api
--
-- Dev org id: 76D26B10-DE16-41D1-96C5-F9BF44226BDF

IF NOT EXISTS (
    SELECT 1 FROM [platform].[OrganisationModules]
    WHERE OrganisationId = '76D26B10-DE16-41D1-96C5-F9BF44226BDF'
      AND ModuleCode = 'POS'
)
BEGIN
    INSERT INTO [platform].[OrganisationModules] (Id, OrganisationId, ModuleCode, IsActive, ActivatedAt)
    VALUES (NEWID(), '76D26B10-DE16-41D1-96C5-F9BF44226BDF', 'POS', 1, GETUTCDATE());
    PRINT 'POS module activated for acme dev org.';
END
ELSE
BEGIN
    UPDATE [platform].[OrganisationModules]
    SET IsActive = 1
    WHERE OrganisationId = '76D26B10-DE16-41D1-96C5-F9BF44226BDF'
      AND ModuleCode = 'POS';
    PRINT 'POS module already existed — set to active.';
END
