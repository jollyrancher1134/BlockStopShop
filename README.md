# BlockStopShop console app

Build the database in SSMS using the team's [FinalProject.sql](https://github.com/jollyrancher1134/BlockStopShop/blob/main/FinalProject.sql) on your local class/test SQL Server. The script rebuilds the BlockStopShop database and replaces its data. The app uses the connection string required by the project instructions, with Windows authentication on the default localhost instance.

We added TrustServerCertificate=True to the connection string so the app connects to a fresh SQL Server install.

From this project folder, run `dotnet run` with the .NET 8 SDK. NuGet restores Microsoft.Data.SqlClient. Type `/help` to see the commands.

## QA and video walkthrough

| Command | Expected result on a fresh build |
| --- | --- |
| `/help` | Lists all seven commands |
| `/shop list` | Shows four seeded listings with shop, item, price and stock |
| `/shop add` | Enter 5, 2, 2, 2.75 and 20 at the five prompts. Listing 5 appears in the list |
| `/price 2 3.00` | Listing 2 changes from 2.50 to 3.00 |
| `/shop remove 4` | Listing 4 disappears. Running it again gives a friendly missing-ID message |
| `/topspenders` | CreeperQueen 250.00, DiamondDave 40.00, OakLeaf42 17.50, in that order |
| `/stop` | Exits the app |

After each write, run this in SSMS to confirm the change directly in the database.

```sql
SELECT listing_id, shop_id, item_id, price, stock
FROM BlockStopShop.economy.shop_listings
ORDER BY listing_id;
```

Also try `/price abc 3.00`, an unknown command, and adding a listing with a nonexistent shop ID. Each should produce an error message and return to the command prompt.
