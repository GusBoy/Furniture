INSERT INTO MapCategoryCustomer
                         (Customer, AshleyCategory, GregCategory, CheckFoSIze, SubCategoryRules)
SELECT        '3753000' AS Expr1, AshleyCategory, GregCategory, CheckForSize, SubCategoryRules
FROM            MapCategory
ORDER BY AshleyCategory

UPDATE MapCategoryCustomer
SET GregCategory = REPLACE(GregCategory, 'Direct to your door', 'Direct Express')
