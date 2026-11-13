-- Filter data generator (openspec/changes/files-only-filters): per-store switches and the last run report.
-- Run once on the database BEFORE deploying the generator that reads them. Repeatable.
-- Same text as FilterAppSettingsSql.AddFeedColumns (FurnitureDatabase); FurnitureService.Checks compares the two.
-- Existing records get LegacyFiles = 1 (they still run the old client); SkipCategories and LastRunReport stay empty.
-- Only an administrator changes these (direct UPDATE); the merchant form does not show them.
IF COL_LENGTH('FilterAppSettingsBigCommerce', 'SkipCategories') IS NULL
  ALTER TABLE FilterAppSettingsBigCommerce ADD SkipCategories nvarchar(max) NULL;
IF COL_LENGTH('FilterAppSettingsBigCommerce', 'LegacyFiles') IS NULL
  ALTER TABLE FilterAppSettingsBigCommerce ADD LegacyFiles bit NOT NULL CONSTRAINT DF_FilterAppSettingsBigCommerce_LegacyFiles DEFAULT 1;
IF COL_LENGTH('FilterAppSettingsBigCommerce', 'LastRunReport') IS NULL
  ALTER TABLE FilterAppSettingsBigCommerce ADD LastRunReport nvarchar(max) NULL;
