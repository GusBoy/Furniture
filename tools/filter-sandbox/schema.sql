-- The filter settings table as the filter code reads it (FurnitureDatabase/FilterAppSettingsSql.cs), for the sandbox only.
IF DB_ID('FilterSandbox') IS NULL CREATE DATABASE FilterSandbox;
GO
USE FilterSandbox;
GO
IF OBJECT_ID('FilterAppSettingsBigCommerce') IS NULL
CREATE TABLE FilterAppSettingsBigCommerce (
  SettingsId uniqueidentifier NOT NULL PRIMARY KEY,
  Name nvarchar(256) NULL, Domain nvarchar(256) NULL, ClientId nvarchar(256) NULL, StoreId nvarchar(64) NULL,
  AccessToken nvarchar(256) NULL, WebDavUser nvarchar(256) NULL, WebDavToken nvarchar(256) NULL, WebDavPath nvarchar(512) NULL,
  DontLoadProductsFromSubCats bit NOT NULL DEFAULT 0, DontAddCatsToFilter bit NOT NULL DEFAULT 0,
  Logins nvarchar(max) NULL, FilterList nvarchar(max) NULL, UserId nvarchar(64) NULL, UserEmail nvarchar(256) NULL,
  CurrentStatus nvarchar(max) NULL, LastSync datetime NULL);
GO
