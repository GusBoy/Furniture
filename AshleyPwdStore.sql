USE [AshleyOriginal]
GO

/****** Object:  Table [dbo].[AshleyPwdStore]    Script Date: 10/27/2023 4:39:13 PM ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[AshleyPwdStore](
	[AshleyPwd] [nvarchar](50) NULL,
	[AshleyLogin] [nvarchar](50) NULL,
	[LoginUser] [nvarchar](50) NULL,
	[Updated] [datetime] NULL,
	[ip] [nvarchar](50) NULL
) ON [PRIMARY]
GO

