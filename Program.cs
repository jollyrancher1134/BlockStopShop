// Name: Mary Jane Mckinnon, Mary Clara Simoglou
// Class: CSE 3153: Database Systems, Section 01
// Term: Fall 2026
// Instructor: Professor Kylie Nowokunski
// Assignment: Final Project (BlockStopShop)
// IDE Name: Visual Studio

/*
 ~ C# imports, so the file can use SQL Server and read numbers the same way on every computer
*/
using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

/*
~ Program is a console app that acts like a Minecraft shop plugin, menu options are commands
    - it connects to the BlockStopShop database

~ References from Powerpoint
    - Module 5 Slides (Slide 16): primary key to foreign key match keeps the data consistent
    - Module 5 Slides (Slide 19): INSERT statement
    - Module 5 Slides (Slide 20): DELETE statement
    - Module 5 Slides (Slide 21): UPDATE statement
    - Module 5 Slides (Slide 38): GROUP BY groups rows that have the same values
    - Module 6 Slides (Slide 11): LEFT OUTER JOIN keeps rows even when there is no match
    - Module 7 Slides (Slide 14): open a connection, execute a query, process the results, close the connection
*/

/*
~ References from Microsoft Learn (C# docs) for the console colors
    - Console.ForegroundColor: sets the color of the text printed in the console
      https://learn.microsoft.com/dotnet/api/system.console.foregroundcolor
    - Console.ResetColor: sets the console colors back to the defaults
      https://learn.microsoft.com/dotnet/api/system.console.resetcolor
    - ConsoleColor: the list of colors to pick from. Red, Green and Yellow
      https://learn.microsoft.com/dotnet/api/system.consolecolor
 */
internal static class Program
{
    // the connection string from the project instructions, windows login on localhost
    private const string ConnectionString =
        "Server=localhost; Database=BlockStopShop; Trusted_Connection=True; TrustServerCertificate=True;";

    /*
    ~ Main method connects to the database, then runs the command menu until /stop is typed
        - if the database isn't there, the app closes 
    */
    private static int Main()
    {
        // Microsoft.Data.SqlClient enables encryption by default. Use a trusted
        // certificate on the local SQL Server if your setup requires one.
        using var connection = new SqlConnection(ConnectionString);

        try
        {
            connection.Open(); // opens the connection
        }

        // if the connection doesn't open, it prints why and closes the app
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex.Number == 4060 // 4060 means the database is missing
                ? "Cannot open BlockStopShop. Check your access and run FinalProject.sql in SSMS if the database is missing."
                : "Cannot connect to SQL Server on localhost. Check that the service is running and your Windows account has access.");
            Console.Error.WriteLine(ex.Message); //  error message
            return 1;
        }

        WriteColor("Connected to BlockStopShop. Type /help for commands.", ConsoleColor.Yellow);

        // keeps asking for commands, only /stop ends the loop
        while (true)
        {
            Console.Write("> ");
            string? input = Console.ReadLine(); // the command the user types

            // if there's no input at all, the app closes
            if (input is null)
                return 0;

            string[] parts = input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries); // splits the command 

            // if the line is blank, it asks again
            if (parts.Length == 0)
                continue;

            // Normalize command words while leaving argument values untouched.
            parts[0] = parts[0].ToLowerInvariant();

            // if it's a /shop command, the second word gets lowercased 
            if (parts.Length > 1 && parts[0] == "/shop")
                parts[1] = parts[1].ToLowerInvariant();

            try
            {
                switch (parts)
                {
                    /*
                    ~ /help prints the menu
                    */
                    case ["/help"]:
                        ShowHelp();
                        break;

                    /*
                    ~ /stop ends the program
                    */
                    case ["/stop"]:
                        return 0;

                    /*
                    ~ /shop list shows every listing (SELECT)
                    */
                    case ["/shop", "list"]:
                        ListShops(connection);
                        break;

                    /*
                    ~ /shop add adds a new listing (INSERT)
                    */
                    case ["/shop", "add"]:
                        AddListing(connection);
                        break;

                    /*
                    ~ /price changes a listing's price (UPDATE)
                    */
                    case ["/price", var priceId, var price]:
                        ChangePrice(connection, priceId, price);
                        break;

                    /*
                    ~ /shop remove deletes a listing (DELETE)
                    */
                    case ["/shop", "remove", var removeId]:
                        RemoveListing(connection, removeId);
                        break;

                    /*
                    ~ /topspenders shows how much each player spent (JOIN with GROUP BY)
                    */
                    case ["/topspenders"]:
                        ShowTopSpenders(connection);
                        break;

                    /*
                    ~ Error Handler
                    */
                    default:
                        WriteColor("Unknown command or incorrect arguments. Type /help for usage.", ConsoleColor.Red);
                        break;
                }
            }

            //  the listing ID is already taken the primary key stops it
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                WriteColor("That listing ID is already in use.", ConsoleColor.Red);
            }

            // the shop or item doesn't exist, the foreign key stops it
            catch (SqlException ex) when (ex.Number == 547)
            {
                WriteColor("Use an existing shop ID and item ID. See /shop list for examples.", ConsoleColor.Red);
            }

            // else database command fail error
            catch (SqlException ex)
            {
                Console.Error.WriteLine($"Database command failed. {ex.Message}");
            }
        }
    }

    /*
    ~ ShowHelp prints the list of commands
    */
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

    /*
    ~ ListShops runs the SELECT and prints every listing
        - the joins swap the shop and item IDs for their names so the list is easier to read
    */
    private static void ListShops(SqlConnection connection)
    {
        using var command = new SqlCommand("""
            SELECT l.listing_id, s.shop_name, i.item_name, l.price, l.stock
            FROM economy.shop_listings AS l
            INNER JOIN economy.shops AS s ON s.shop_id = l.shop_id
            INNER JOIN economy.items AS i ON i.item_id = l.item_id
            ORDER BY l.listing_id;
            """, connection);
        using var rows = command.ExecuteReader(); // runs the query

        // prints the column names
        WriteColor($"{"ID",10}  {"Shop",-20}  {"Item",-20}  {"Price",12}  {"Stock",10}", ConsoleColor.Yellow);

        // goes through each row and prints it on one line
        while (rows.Read())
            Console.WriteLine($"{rows.GetInt32(0),10}  {rows.GetString(1),-20}  {rows.GetString(2),-20}  {rows.GetDecimal(3),12:F2}  {rows.GetInt32(4),10}");
    }

    /*
    ~ AddListing asks for the 5 values one at a time, THEN runs the INSERT
        - the values go in as parameters versus into the SQL
    */
    private static void AddListing(SqlConnection connection)
    {
        // if any of the IDs aren't a whole number, the listing is not added
        if (!TryReadInt("Listing ID", 1, out int listingId) ||
            !TryReadInt("Shop ID", 1, out int shopId) ||
            !TryReadInt("Item ID", 1, out int itemId))
            return;

        Console.Write("Price: ");

        // if the price isn't a real amount the listing is not added
        if (!TryParsePrice(Console.ReadLine(), out decimal price))
        {
            WriteColor("Enter a price from 0.00 through 99999999.99 with at most two decimal places.", ConsoleColor.Red);
            return;
        }

        // if the stock isn't 0 or more, the listing is not added
        if (!TryReadInt("Stock", 0, out int stock))
            return;

        using var command = new SqlCommand("""
            INSERT INTO economy.shop_listings (listing_id, shop_id, item_id, price, stock)
            VALUES (@listing_id, @shop_id, @item_id, @price, @stock);
            """, connection);

        // fills in each parameter
        command.Parameters.Add("@listing_id", SqlDbType.Int).Value = listingId;
        command.Parameters.Add("@shop_id", SqlDbType.Int).Value = shopId;
        command.Parameters.Add("@item_id", SqlDbType.Int).Value = itemId;
        AddPriceParameter(command, price);
        command.Parameters.Add("@stock", SqlDbType.Int).Value = stock;

        command.ExecuteNonQuery(); // runs the INSERT
        WriteColor($"Listing {listingId} added.", ConsoleColor.Green);
    }

    /*
    ~ ChangePrice runs the UPDATE on one listing's price
    */
    private static void ChangePrice(SqlConnection connection, string idText, string priceText)
    {
        // if the ID or price was typed wrong it shows how to use the command
        if (!int.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out int listingId) ||
            listingId <= 0 || !TryParsePrice(priceText, out decimal price))
        {
            WriteColor("Use /price <positive listing ID> <price>, with up to two decimal places.", ConsoleColor.Red);
            return;
        }

        using var command = new SqlCommand("""
            UPDATE economy.shop_listings SET price = @price WHERE listing_id = @listing_id;
            """, connection);
        command.Parameters.Add("@listing_id", SqlDbType.Int).Value = listingId;
        AddPriceParameter(command, price);

        // runs the UPDATE and saves how many rows changed
        int changed = command.ExecuteNonQuery();

        // if 0 rows changed the listing ist there
        if (changed == 0)
        {
            WriteColor($"Listing {listingId} was not found.", ConsoleColor.Red);
        }

        // else the price gets updated
        else
        {
            WriteColor($"Listing {listingId} price updated to {price:F2}.", ConsoleColor.Green);
        }
    }

    /*
    ~ RemoveListing runs the DELETE on the listing
    */
    private static void RemoveListing(SqlConnection connection, string idText)
    {
        // if the ID isn't a positive whole number  it shows how to use the command
        if (!int.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out int listingId) ||
            listingId <= 0)
        {
            WriteColor("Use /shop remove <positive listing ID>.", ConsoleColor.Red);
            return;
        }

        using var command = new SqlCommand("""
            DELETE FROM economy.shop_listings WHERE listing_id = @listing_id;
            """, connection);
        command.Parameters.Add("@listing_id", SqlDbType.Int).Value = listingId;

        // runs the DELETE and saves how many rows were deleted
        int deleted = command.ExecuteNonQuery();

        // if 0 rows were deleted,   the listing wasnt found
        if (deleted == 0)
        {
            WriteColor($"Listing {listingId} was not found.", ConsoleColor.Red);
        }

        // else the listing gets removed
        else
        {
            WriteColor($"Listing {listingId} removed.", ConsoleColor.Green);
        }
    }

    /*
    ~ ShowTopSpenders adds up how much each player spent, highest first
        - LEFT JOIN keeps players who never bought anything, and COALESCE shows them as 0
        - GROUP BY creates a total per player
    */
    private static void ShowTopSpenders(SqlConnection connection)
    {
        using var command = new SqlCommand("""
            SELECT p.username, COALESCE(SUM(b.total_paid), 0) AS total_spent
            FROM economy.players AS p
            LEFT JOIN economy.purchases AS b ON b.buyer_id = p.player_id
            GROUP BY p.player_id, p.username
            ORDER BY total_spent DESC, p.username, p.player_id;
            """, connection);
        using var rows = command.ExecuteReader(); //  runs the query

        // prints the column names
        WriteColor($"{"Player",-16}  {"Coins spent",12}", ConsoleColor.Yellow);

        // goes through each player and prints their total
        while (rows.Read())
            Console.WriteLine($"{rows.GetString(0),-16}  {rows.GetDecimal(1),12:F2}");
    }

    /*
    ~ TryReadInt asks for a whole number and checks it's at least the minimum
    */
    private static bool TryReadInt(string label, int minimum, out int value)
    {
        Console.Write($"{label}: ");

        // if it's a whole number and big enough it passes
        if (int.TryParse(Console.ReadLine()?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value >= minimum)
            return true;

        // else it shows what was wrong from the entry
        WriteColor($"{label} must be a whole number of at least {minimum}.", ConsoleColor.Red);
        return false;
    }

    /*
    ~ TryParsePrice checks the price fits DECIMAL(10,2)
        - cannt be negative!
    */
    private static bool TryParsePrice(string? text, out decimal price)
    {
        return decimal.TryParse(text?.Trim(), NumberStyles.AllowDecimalPoint,
                   CultureInfo.InvariantCulture, out price)
            && price >= 0 && price <= 99_999_999.99m
            && decimal.Round(price, 2) == price;
    }

    /*
    ~ AddPriceParameter adds @price so it matches the DECIMAL(10,2) price column
    */
    private static void AddPriceParameter(SqlCommand command, decimal value)
    {
        SqlParameter parameter = command.Parameters.Add("@price", SqlDbType.Decimal);
        parameter.Precision = 10; // 10 digits total
        parameter.Scale = 2; // 2 of them after the decimal
        parameter.Value = value;
    }

    /*
    ~ WriteColor takes the print inside the console and color coordinates the commands
    */
    private static void WriteColor(string text, ConsoleColor color)
    {
        // sets the color
        Console.ForegroundColor = color;
        //prints the text
        Console.WriteLine(text);
        // resets the color so it doesnt accidentally color any other text inside the console
        Console.ResetColor();
    }
}