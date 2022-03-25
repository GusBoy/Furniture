CREATE TABLE dbo.MapCategory
	(
	MapCategoryId int NOT NULL IDENTITY (1, 1),
	AshleyCategory nvarchar(500) NULL,
	GregCategory nvarchar(500) NULL
	)  ON [PRIMARY]
GO
ALTER TABLE dbo.MapCategory ADD CONSTRAINT
	PK_MapCategory PRIMARY KEY CLUSTERED 
	(
	MapCategoryId
	) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

INSERT INTO MAPCategory (AshleyCategory)
SELECT DISTinct Category from ProductImported order by 1

UPDATE MapCategory  SET GregCategory = (select top 1  CategoryWondersign from ProductImported pi where  pi.Category=MapCategory.AshleyCategory );



						UPDATE ProductImported  SET 
                        CategoryWondersign = '';

                        UPDATE ProductImported  SET 
                        CategoryWondersign = (select Category from GregProducts where GregProducts.sku = ProductImported.Sku);

                        UPDATE ProductImported  SET 
                        CategoryWondersign = (SElECT top 1 GregProducts.Category from GregProducts where GregProducts.sku = SUBSTRING(ProductImported.ComplexSku,0, CHARINDEX ('/', ProductImported.ComplexSku)) )
                        where CategoryWondersign = '' OR CategoryWondersign is null;

                        UPDATE ProductImported  SET 
                        CategoryWondersign = (SELECT top 1 p.CategoryWondersign from ProductImported p where p.Category = ProductImported.category and p.CategoryWondersign<>'' and not p.CategoryWondersign is null)
                        where CategoryWondersign = '' OR CategoryWondersign is null;
						 
                        UPDATE ProductImported  SET 
                        CategoryWondersign = '' where CategoryWondersign is null;
    
                        UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, '/', '-');
    
                        UPDATE ProductImported SET CategoryWondersign = Category
                        where CategoryWondersign = '' OR CategoryWondersign is null;
                        

						 UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, 'Furniture - Bedroom Packages -', 'Bedroom - ');
						 UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, 'Furniture - Home Office Packages - ', 'Home Office - ');
						 UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, 'Furniture - Kitchen and Dining Room Packages - ', 'Dining Room - ');
						 UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, 'Furniture - Living Room Packages - ', 'Living Room - ');
						UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, 'Furniture - Living Room -', 'Living Room - '); 
						UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, 'Furniture - Entryway - Storage', 'Home Office - Entryway Storage');
					    UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, 'Home Decor - Pet', 'Home Accents - Pet');
						UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, 'Kids - Furniture Packages - ', 'Bedroom - Kids - ');
						UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, 'Kids - Furniture - ', 'Bedroom - Kids - Bunk Beds');
						 UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, ' (2)', '');
						 