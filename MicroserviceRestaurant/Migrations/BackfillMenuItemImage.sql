UPDATE dbo.MenuItems
SET ImageUrl = CONCAT('/images/menu/', RestaurantId, '/', Id, '.jpg')
WHERE ImageUrl IS NULL OR LTRIM(RTRIM(ImageUrl)) = '';
