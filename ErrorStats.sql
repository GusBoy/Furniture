 SELECT  'No Images',COUNT(*)
  FROM [ProductImported]
  where SyncError is not null
  and SyncError like 'HttpStatus:400%'
  

SELECT 'Duplicate name',COUNT(*)
  FROM [ProductImported]
  where SyncError is not null
    --and SyncError like 'HttpStatus:400%'
  and SyncError  like 'HttpStatus:409 The product name is a duplicate%'
  
  
   
SELECT 'Variant problems',COUNT(*)
  FROM [ProductImported]
  where SyncError is not null
  and SyncError not like 'HttpStatus:400%'
  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'
 and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%'
  

   
 
SELECT 'Video problems',COUNT(*)
  FROM [ProductImported]
  where SyncError is not null
  and SyncError not like 'HttpStatus:400%'
  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'
 and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%'
 and SyncError like 'HttpStatus:409 Video%'

  




SELECT 'sort_order missing field',COUNT(*)
  FROM [ProductImported]
  where SyncError is not null
  and SyncError not like 'HttpStatus:400%'
  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'
 and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%'
 and SyncError not  like 'HttpStatus:409 Video%'
  and SyncError     like '%sort_order, Please provide a sort_order.%'
  
 
SELECT  'weight missing field',COUNT(*)
  FROM [ProductImported]
  where SyncError is not null
  and SyncError not like 'HttpStatus:400%'
  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'
 and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%'
 and SyncError not  like 'HttpStatus:409 Video%'
 and SyncError  not   like '%sort_order, Please provide a sort_order.%'
 and SyncError     like '%weight, Please provide%'
  



 
SELECT 'BigCommerce Server error',COUNT(*)

  FROM [ProductImported]
  where SyncError is not null
  and SyncError not like 'HttpStatus:400%'
  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'
 and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%'
 and SyncError not  like 'HttpStatus:409 Video%'
 and SyncError  not   like '%sort_order, Please provide a sort_order.%'
 and SyncError  not   like '%weight, Please provide%'
 and SyncError     like 'HttpStatus:500 The remote server returned an error: (500) Internal Server Error.%'
  


 
SELECT  'Error on our side null values',COUNT(*)
  FROM [ProductImported]
  where SyncError is not null
  and SyncError not like 'HttpStatus:400%'
  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'
 and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%'
 and SyncError not  like 'HttpStatus:409 Video%'
 and SyncError  not   like '%sort_order, Please provide a sort_order.%'
 and SyncError  not   like '%weight, Please provide%'
 and SyncError  not   like 'HttpStatus:500 The remote server returned an error: (500) Internal Server Error.%'
 and SyncError    like 'Object reference not set to an instance of an object.%'
  

  SELECT  'Other error',COUNT(*)
  FROM [ProductImported]
  where SyncError is not null
  and SyncError not like 'HttpStatus:400%'
  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'
 and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%'
 and SyncError not  like 'HttpStatus:409 Video%'
 and SyncError  not   like '%sort_order, Please provide a sort_order.%'
 and SyncError  not   like '%weight, Please provide%'
 and SyncError  not   like 'HttpStatus:500 The remote server returned an error: (500) Internal Server Error.%'
 and SyncError  not  like 'Object reference not set to an instance of an object.%'
  

  SELECT    'Out of Stock' ,   count(*)
FROM            ProductImported p
where p.Status in ('C','N') and Category not like 'Component%'  and (Select top 1  IsOutOfStock from ProductAvailable  Where sku=p.Sku order by LastUpdate desc)=1

SELECT    'In stock ' ,   count(*)
FROM            ProductImported p
where p.Status in ('C','N') and Category not like 'Component%' and (Select top 1  IsOutOfStock from ProductAvailable Where sku=p.Sku order by LastUpdate desc)=0