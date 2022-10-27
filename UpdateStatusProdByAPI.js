SELECT        ProductImported.Sku, ProductImported.Status, SUBSTRING(ProductImportedAPI.Status + '', 0, 2) AS Expr1
FROM            ProductImported INNER JOIN
ProductImportedAPI ON ProductImported.Sku = ProductImportedAPI.Sku
where ProductImported.Status <> SUBSTRING(ProductImportedAPI.Status, 0, 2)





UPDATE       ProductImported
SET                Status = SUBSTRING(ProductImportedAPI.Status, 0, 2)
FROM            ProductImported INNER JOIN
ProductImportedAPI ON ProductImported.Sku = ProductImportedAPI.Sku AND ProductImported.Status <> SUBSTRING(ProductImportedAPI.Status, 0, 2)