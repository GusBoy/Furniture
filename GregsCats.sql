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
						 