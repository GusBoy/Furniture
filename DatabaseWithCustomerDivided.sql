USE [master]
GO
/****** Object:  Database [AshleyOuttenN]    Script Date: 6/1/2023 4:33:38 PM ******/
CREATE DATABASE [AshleyOuttenN]
 CONTAINMENT = NONE
 ON  PRIMARY 
( NAME = N'AshleyOriginal', FILENAME = N'H:\database\AshleyOuttenN.mdf' , SIZE = 1187840KB , MAXSIZE = UNLIMITED, FILEGROWTH = 65536KB )
 LOG ON 
( NAME = N'AshleyOriginal_log', FILENAME = N'H:\database\AshleyOuttenN_log.ldf' , SIZE = 729088KB , MAXSIZE = 2048GB , FILEGROWTH = 65536KB )
GO
ALTER DATABASE [AshleyOuttenN] SET COMPATIBILITY_LEVEL = 130
GO
IF (1 = FULLTEXTSERVICEPROPERTY('IsFullTextInstalled'))
begin
EXEC [AshleyOuttenN].[dbo].[sp_fulltext_database] @action = 'enable'
end
GO
ALTER DATABASE [AshleyOuttenN] SET ANSI_NULL_DEFAULT OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET ANSI_NULLS OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET ANSI_PADDING OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET ANSI_WARNINGS OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET ARITHABORT OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET AUTO_CLOSE ON 
GO
ALTER DATABASE [AshleyOuttenN] SET AUTO_SHRINK OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET AUTO_UPDATE_STATISTICS ON 
GO
ALTER DATABASE [AshleyOuttenN] SET CURSOR_CLOSE_ON_COMMIT OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET CURSOR_DEFAULT  GLOBAL 
GO
ALTER DATABASE [AshleyOuttenN] SET CONCAT_NULL_YIELDS_NULL OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET NUMERIC_ROUNDABORT OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET QUOTED_IDENTIFIER OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET RECURSIVE_TRIGGERS OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET  DISABLE_BROKER 
GO
ALTER DATABASE [AshleyOuttenN] SET AUTO_UPDATE_STATISTICS_ASYNC OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET DATE_CORRELATION_OPTIMIZATION OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET TRUSTWORTHY OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET ALLOW_SNAPSHOT_ISOLATION OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET PARAMETERIZATION SIMPLE 
GO
ALTER DATABASE [AshleyOuttenN] SET READ_COMMITTED_SNAPSHOT OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET HONOR_BROKER_PRIORITY OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET RECOVERY SIMPLE 
GO
ALTER DATABASE [AshleyOuttenN] SET  MULTI_USER 
GO
ALTER DATABASE [AshleyOuttenN] SET PAGE_VERIFY CHECKSUM  
GO
ALTER DATABASE [AshleyOuttenN] SET DB_CHAINING OFF 
GO
ALTER DATABASE [AshleyOuttenN] SET FILESTREAM( NON_TRANSACTED_ACCESS = OFF ) 
GO
ALTER DATABASE [AshleyOuttenN] SET TARGET_RECOVERY_TIME = 60 SECONDS 
GO
ALTER DATABASE [AshleyOuttenN] SET DELAYED_DURABILITY = DISABLED 
GO
ALTER DATABASE [AshleyOuttenN] SET QUERY_STORE = OFF
GO
USE [AshleyOuttenN]
GO
/****** Object:  User [saa]    Script Date: 6/1/2023 4:33:38 PM ******/
CREATE USER [saa] FOR LOGIN [saa] WITH DEFAULT_SCHEMA=[dbo]
GO
/****** Object:  User [demoOrange323]    Script Date: 6/1/2023 4:33:38 PM ******/
CREATE USER [demoOrange323] WITHOUT LOGIN WITH DEFAULT_SCHEMA=[dbo]
GO
ALTER ROLE [db_owner] ADD MEMBER [saa]
GO
ALTER ROLE [db_owner] ADD MEMBER [demoOrange323]
GO
/****** Object:  Table [dbo].[CustomNames]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CustomNames](
	[Sku] [varchar](50) NULL,
	[ProductNameCustom] [nvarchar](1000) NULL
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ItemStatusWeeklyResultsDirect]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ItemStatusWeeklyResultsDirect](
	[Sku] [nvarchar](50) NOT NULL,
	[ItemFreight] [decimal](18, 0) NULL,
	[ItemSellPrice] [decimal](18, 0) NULL,
	[Status] [nvarchar](1) NULL,
	[Description] [nvarchar](250) NULL,
	[week1Date] [datetime] NULL,
	[week1Qty] [int] NULL,
	[week2Date] [datetime] NULL,
	[week2Qty] [int] NULL,
	[week3Date] [datetime] NULL,
	[week3Qty] [int] NULL,
	[week4Date] [datetime] NULL,
	[week4Qty] [int] NULL,
	[week5Date] [datetime] NULL,
	[week5Qty] [int] NULL,
	[week6Date] [datetime] NULL,
	[week6Qty] [int] NULL,
	[week7Date] [datetime] NULL,
	[week7Qty] [int] NULL,
	[itemCubesFt] [decimal](18, 0) NULL,
	[itemCubesM] [decimal](18, 0) NULL,
	[Warehouse] [nvarchar](50) NULL,
	[Customer] [nvarchar](50) NULL,
	[ItemStatusWeeklyResultsDirectId] [uniqueidentifier] NOT NULL,
	[DateUpdated] [datetime] NULL,
 CONSTRAINT [PK_ItemStatusWeeklyResultsDirect] PRIMARY KEY NONCLUSTERED 
(
	[ItemStatusWeeklyResultsDirectId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[MapCategory]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[MapCategory](
	[MapCategoryId] [int] IDENTITY(1,1) NOT NULL,
	[AshleyCategory] [nvarchar](500) NULL,
	[GregCategory] [nvarchar](500) NULL,
	[CheckForSize] [bit] NULL,
	[SubCategoryRules] [varchar](1000) NULL,
 CONSTRAINT [PK_MapCategory] PRIMARY KEY CLUSTERED 
(
	[MapCategoryId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[MapCategoryCustomer]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[MapCategoryCustomer](
	[Customer] [nvarchar](50) NULL,
	[MapCategoryId] [int] IDENTITY(1,1) NOT NULL,
	[AshleyCategory] [nvarchar](500) NULL,
	[GregCategory] [nvarchar](500) NULL,
	[CheckForSize] [bit] NULL,
	[SubCategoryRules] [varchar](1000) NULL,
 CONSTRAINT [PK_MapCategoryCustomer] PRIMARY KEY CLUSTERED 
(
	[MapCategoryId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ProductAvailable]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ProductAvailable](
	[ProductAvailableId] [bigint] IDENTITY(1,1) NOT NULL,
	[Sku] [nvarchar](50) NULL,
	[Quantity] [int] NULL,
	[Price] [money] NULL,
	[LastUpdate] [datetime] NULL,
	[IsOutOfStock] [bit] NULL,
	[Unavailable] [bit] NULL,
	[Warehouse] [nvarchar](15) NULL,
 CONSTRAINT [PK_ProductAvalaible] PRIMARY KEY CLUSTERED 
(
	[ProductAvailableId] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ProductAvailableCustomer]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ProductAvailableCustomer](
	[ProductAvailableId] [bigint] IDENTITY(1,1) NOT NULL,
	[Sku] [nvarchar](50) NULL,
	[Quantity] [int] NULL,
	[Price] [money] NULL,
	[LastUpdate] [datetime] NULL,
	[IsOutOfStock] [bit] NULL,
	[Unavailable] [bit] NULL,
	[Warehouse] [nvarchar](15) NULL,
	[Customer] [nvarchar](50) NULL,
 CONSTRAINT [PK_ProductAvalaibleCustomer] PRIMARY KEY CLUSTERED 
(
	[ProductAvailableId] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ProductImported]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ProductImported](
	[Sku] [nvarchar](50) NOT NULL,
	[Data] [ntext] NULL,
	[LastUpdate] [datetime] NULL,
	[FullData] [ntext] NULL,
	[LastUpdateFull] [datetime] NULL,
	[SeriesId] [nvarchar](50) NULL,
	[Category] [nvarchar](500) NULL,
	[Status] [nvarchar](20) NULL,
	[BrandName] [nvarchar](200) NULL,
	[ProductName] [nvarchar](1000) NULL,
	[ComplexSku] [nvarchar](100) NULL,
	[Sync2BC] [int] NULL,
	[SyncError] [nvarchar](600) NULL,
	[Sync2BCdate] [datetime] NULL,
	[CategoryWondersign] [nvarchar](500) NULL,
	[Dimensions] [nvarchar](2500) NULL,
	[Subscribe] [bit] NULL,
	[ProductNameCustom] [nvarchar](1000) NULL,
	[Sync2Variant] [datetime] NULL,
 CONSTRAINT [PK_ProductImported] PRIMARY KEY CLUSTERED 
(
	[Sku] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ProductImportedAPI]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ProductImportedAPI](
	[Sku] [nvarchar](50) NOT NULL,
	[Data] [ntext] NULL,
	[LastUpdate] [datetime] NULL,
	[FullData] [ntext] NULL,
	[LastUpdateFull] [datetime] NULL,
	[SeriesId] [nvarchar](50) NULL,
	[Category] [nvarchar](500) NULL,
	[Status] [nvarchar](20) NULL,
	[BrandName] [nvarchar](200) NULL,
	[ComplexSku] [nvarchar](50) NULL,
	[ProductName] [nvarchar](400) NULL,
 CONSTRAINT [PK_ProductImportedAPI] PRIMARY KEY CLUSTERED 
(
	[Sku] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ProductImportedCustomer]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ProductImportedCustomer](
	[Id] [uniqueidentifier] NOT NULL,
	[Customer] [nvarchar](50) NULL,
	[Warehouse] [nvarchar](50) NULL,
	[Sku] [nvarchar](50) NOT NULL,
	[Data] [ntext] NULL,
	[LastUpdate] [datetime] NULL,
	[FullData] [ntext] NULL,
	[LastUpdateFull] [datetime] NULL,
	[SeriesId] [nvarchar](50) NULL,
	[Category] [nvarchar](500) NULL,
	[Status] [nvarchar](20) NULL,
	[BrandName] [nvarchar](200) NULL,
	[ProductName] [nvarchar](1000) NULL,
	[ComplexSku] [nvarchar](100) NULL,
	[Sync2BC] [int] NULL,
	[SyncError] [nvarchar](600) NULL,
	[Sync2BCdate] [datetime] NULL,
	[CategoryWondersign] [nvarchar](500) NULL,
	[Dimensions] [nvarchar](2500) NULL,
	[Subscribe] [bit] NULL,
	[ProductNameCustom] [nvarchar](1000) NULL,
 CONSTRAINT [PK_ProductImportedCustomer] PRIMARY KEY NONCLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[State]    Script Date: 6/1/2023 4:33:38 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[State](
	[PageLoadProductAPI] [int] NULL,
	[PageLoadProductDirect] [int] NULL,
	[LastBigCommerceUploadSku] [nvarchar](50) NULL,
	[LastDirectImportSku] [nvarchar](50) NULL,
	[LastApiImportSku] [nvarchar](50) NULL,
	[CUSTOMER] [nvarchar](50) NOT NULL,
 CONSTRAINT [PK_State] PRIMARY KEY CLUSTERED 
(
	[CUSTOMER] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_ProductAvalaible]    Script Date: 6/1/2023 4:33:38 PM ******/
CREATE NONCLUSTERED INDEX [IX_ProductAvalaible] ON [dbo].[ProductAvailable]
(
	[Sku] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
ALTER TABLE [dbo].[MapCategory] ADD  CONSTRAINT [DF_MapCategory_CheckForSize]  DEFAULT ((0)) FOR [CheckForSize]
GO
ALTER TABLE [dbo].[MapCategory] ADD  DEFAULT ('') FOR [SubCategoryRules]
GO
ALTER TABLE [dbo].[MapCategoryCustomer] ADD  CONSTRAINT [DF__MapCatego__SubCa__0539C240]  DEFAULT ('') FOR [SubCategoryRules]
GO
ALTER TABLE [dbo].[ProductImported] ADD  CONSTRAINT [DF__ProductIm__Brand__19AACF41]  DEFAULT ('') FOR [BrandName]
GO
ALTER TABLE [dbo].[ProductImported] ADD  CONSTRAINT [DF__ProductIm__Categ__7908F585]  DEFAULT ('') FOR [CategoryWondersign]
GO
ALTER TABLE [dbo].[ProductImportedCustomer] ADD  CONSTRAINT [DF__ProductIm__Brand__19AACF41C]  DEFAULT ('') FOR [BrandName]
GO
ALTER TABLE [dbo].[ProductImportedCustomer] ADD  CONSTRAINT [DF__ProductIm__Categ__7908F585C]  DEFAULT ('') FOR [CategoryWondersign]
GO
ALTER TABLE [dbo].[ProductAvailable]  WITH CHECK ADD  CONSTRAINT [FK_ProductAvalaible_ProductImported] FOREIGN KEY([Sku])
REFERENCES [dbo].[ProductImported] ([Sku])
ON UPDATE CASCADE
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[ProductAvailable] CHECK CONSTRAINT [FK_ProductAvalaible_ProductImported]
GO
USE [master]
GO
ALTER DATABASE [AshleyOuttenN] SET  READ_WRITE 
GO
