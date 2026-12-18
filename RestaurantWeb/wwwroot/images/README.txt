IMAGE PLACEMENT GUIDE

Background image:
  wwwroot/images/background.jpg

Meal images use this naming convention:
  wwwroot/images/menu/{RestaurantId}/{MenuItemId}.jpg

Examples:
  wwwroot/images/menu/1/1.jpg
  wwwroot/images/menu/1/2.jpg
  wwwroot/images/menu/2/5.jpg

Supported common formats can be used by changing the ImageUrl in the database/API.
The current automatic default path uses .jpg.
The image files are served by RestaurantWeb; ImageUrl is stored with each MenuItem in RestaurantDB.
