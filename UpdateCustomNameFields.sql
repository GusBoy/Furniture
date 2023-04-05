UPDATE ProductImported  
SET ProductNameCustom = (select top 1 ProductNameCustom From CustomNames where ProductImported.Sku=CustomNames.Sku)


UPDATE ProductImportedCustomer  
SET ProductNameCustom = (select top 1 ProductNameCustom From CustomNames where ProductImportedCustomer.Sku=CustomNames.Sku)