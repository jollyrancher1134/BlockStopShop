using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

internal static class Program
{
    private const string ConnectionString =
        "Server=localhost; Database=BlockStopShop; Trusted_Connection=True;";

    private static int Main()
    {
        // Microsoft.Data.SqlClient enables encryption by default. Use a trusted
        // certificate on the local SQL Server if your setup requires one.
        using var connection = new SqlConnection(ConnectionString);
        try
        {
            connection.Open();
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex.Number == 4060
                ? "Cannot open BlockStopShop. Check your access and run FinalProject.sql in SSMS if the database is missing."
                : "Cannot connect to SQL Server on localhost. Check that the service is running and your Windows account has access.");
            Console.Error.WriteLine(ex.Message);
            return 1;
        }

        Console.WriteLine("Connected to BlockStopShop. Type /help for commands.");
        while (true)
        {
            Console.Write("> ");
            string? input = Console.ReadLine();
            if (input is null)
                return 0;

            string[] parts = input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                continue;

            // Normalize command words while leaving argument values untouched.
            parts[0] = parts[0].ToLowerInvariant();
            if (parts.Length > 1 && parts[0] == "/shop")
                parts[1] = parts[1].ToLowerInvariant();

            try
            {
                switch (parts)
                {
                    case ["/help"]:
                        ShowHelp();
                        break;
                    case ["/stop"]:
                        return 0;
                    case ["/shop", "list"]:
                        ListShops(connection);
                        break;
                    case ["/shop", "add"]:
                        AddListing(connection);
                        break;
                    case ["/price", var priceId, var price]:
                        ChangePrice(connection, priceId, price);
                        break;
                    case ["/shop", "remove", var removeId]:
                        RemoveListing(connection, removeId);
                        break;
                    case ["/topspenders"]:
                        ShowTopSpenders(connection);
                        break;
                    default:
                        Console.WriteLine("Unknown command or incorrect arguments. Type /help for usage.");
                        break;
                }
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                Console.WriteLine("That listing ID is already in use.");
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                Console.WriteLine("Use an existing shop ID and item ID. See /shop list for examples.");
            }
            catch (SqlException ex)
            {
                Console.Error.WriteLine($"Database command failed. {ex.Message}");
            }
        }
    }

    private static void ShowHelp()
    {
        Console.WriteLine("""
            /help                         Show this menu
            /shop list                    Show all listings
            /shop add                     Add a listing using five prompts
            /price <listing ID> <price>   Update a listing price
            /shop remove <listing ID>     Remove a listing
            /topspenders                  Show total coins spent per player
            /stop                         Close the app
            """);
    }

    private static void ListShops(SqlConnection connection)
    {
        using var command = new SqlCommand("""
            SELECT l.listing_id, s.shop_name, i.item_name, l.price, l.stock
            FROM economy.shop_listings AS l
            INNER JOIN economy.shops AS s ON s.shop_id = l.shop_id
            INNER JOIN economy.items AS i ON i.item_id = l.item_id
            ORDER BY l.listing_id;
            """, connection);
        using var rows = command.ExecuteReader();
        Console.WriteLine($"{"ID",10}  {"Shop",-50}  {"Item",-50}  {"Price",12}  {"Stock",10}");
        while (rows.Read())
            Console.WriteLine($"{rows.GetInt32(0),10}  {rows.GetString(1),-50}  {rows.GetString(2),-50}  {rows.GetDecimal(3),12:F2}  {rows.GetInt32(4),10}");
    }

    private static void AddListing(SqlConnection connection)
    {
        if (!TryReadInt("Listing ID", 1, out int listingId) ||
            !TryReadInt("Shop ID", 1, out int shopId) ||
            !TryReadInt("Item ID", 1, out int itemId))
            return;

        Console.Write("Price: ");
        if (!TryParsePrice(Console.ReadLine(), out decimal price))
        {
            Console.WriteLine("Enter a price from 0.00 through 99999999.99 with at most two decimal places.");
            return;
        }

        if (!TryReadInt("Stock", 0, out int stock))
            return;

        using var command = new SqlCommand("""
            INSERT INTO economy.shop_listings (listing_id, shop_id, item_id, price, stock)
            VALUES (@listing_id, @shop_id, @item_id, @price, @stock);
            """, connection);
        command.Parameters.Add("@listing_id", SqlDbType.Int).Value = listingId;
        command.Parameters.Add("@shop_id", SqlDbType.Int).Value = shopId;
        command.Parameters.Add("@item_id", SqlDbType.Int).Value = itemId;
        AddPriceParameter(command, price);
        command.Parameters.Add("@stock", SqlDbType.Int).Value = stock;
        command.ExecuteNonQuery();
        Console.WriteLine($"Listing {listingId} added.");
    }

    private static void ChangePrice(SqlConnection connection, string idText, string priceText)
    {
        if (!int.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out int listingId) ||
            listingId <= 0 || !TryParsePrice(priceText, out decimal price))
        {
            Console.WriteLine("Use /price <positive listing ID> <price>, with up to two decimal places.");
            return;
        }

        using var command = new SqlCommand("""
            UPDATE economy.shop_listings SET price = @price WHERE listing_id = @listing_id;
            """, connection);
        command.Parameters.Add("@listing_id", SqlDbType.Int).Value = listingId;
        AddPriceParameter(command, price);
        Console.WriteLine(command.ExecuteNonQuery() == 0
            ? $"Listing {listingId} was not found."
            : $"Listing {listingId} price updated to {price:F2}.");
    }

    private static void RemoveListing(SqlConnection connection, string idText)
    {
        if (!int.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out int listingId) ||
            listingId <= 0)
        {
            Console.WriteLine("Use /shop remove <positive listing ID>.");
            return;
        }

        using var command = new SqlCommand("""
            DELETE FROM economy.shop_listings WHERE listing_id = @listing_id;
            """, connection);
        command.Parameters.Add("@listing_id", SqlDbType.Int).Value = listingId;
        Console.WriteLine(command.ExecuteNonQuery() == 0
            ? $"Listing {listingId} was not found."
            : $"Listing {listingId} removed.");
    }

    private static void ShowTopSpenders(SqlConnection connection)
    {
        using var command = new SqlCommand("""
            SELECT p.username, COALESCE(SUM(b.total_paid), 0) AS total_spent
            FROM economy.players AS p
            LEFT JOIN economy.purchases AS b ON b.buyer_id = p.player_id
            GROUP BY p.player_id, p.username
            ORDER BY total_spent DESC, p.username, p.player_id;
            """, connection);
        using var rows = command.ExecuteReader();
        Console.WriteLine($"{"Player",-16}  {"Coins spent",12}");
        while (rows.Read())
            Console.WriteLine($"{rows.GetString(0),-16}  {rows.GetDecimal(1),12:F2}");
    }

    private static bool TryReadInt(string label, int minimum, out int value)
    {
        Console.Write($"{label}: ");
        if (int.TryParse(Console.ReadLine()?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value >= minimum)
            return true;

        Console.WriteLine($"{label} must be a whole number of at least {minimum}.");
        return false;
    }

    private static bool TryParsePrice(string? text, out decimal price)
    {
        return decimal.TryParse(text?.Trim(), NumberStyles.AllowDecimalPoint,
                   CultureInfo.InvariantCulture, out price)
            && price >= 0 && price <= 99_999_999.99m
            && decimal.Round(price, 2) == price;
    }

    private static void AddPriceParameter(SqlCommand command, decimal value)
    {
        SqlParameter parameter = command.Parameters.Add("@price", SqlDbType.Decimal);
        parameter.Precision = 10;
        parameter.Scale = 2;
        parameter.Value = value;
    }
}
