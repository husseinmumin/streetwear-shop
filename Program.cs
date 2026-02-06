using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        string connectionString = "REMOVED_FOR_SECURITY";

        List<(string Product, int Quantity, decimal Price)> cart = new List<(string, int, decimal)>();

        bool running = true;

        while (running)
        {


            Console.Clear();

            await ShowFeaturedProducts(connectionString);

            Console.WriteLine("========================================");
            Console.WriteLine("            STREETWEAR SHOP");
            Console.WriteLine("========================================");
            Console.WriteLine("Offer 1: 20% off Hoodies");
            Console.WriteLine("Offer 2: Buy 2 Caps, get 1 free");
            Console.WriteLine("Offer 3: Free shipping over 500 kr\n");

            Console.WriteLine("1. View products");
            Console.WriteLine("2. View categories");
            Console.WriteLine("3. View best-selling product");
            Console.WriteLine("4. View your cart");
            Console.WriteLine("5. Checkout");
            Console.WriteLine("6. Admin");
            Console.WriteLine("0. Exit");
            Console.Write("\nChoose an option: ");

            string choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    await ShowProducts(connectionString, cart);
                    break;
                case "2":
                    await ShowCategories(connectionString);
                    break;
                case "3":
                    ShowBestSeller(connectionString);
                    break;
                case "4":
                    ShowCart(cart);
                    break;
                case "5":
                    await Checkout(connectionString, cart);
                    break;
                case "6":
                    await AdminMenu(connectionString);
                    break;
                case "0":
                    running = false;
                    break;
                default:
                    Console.WriteLine("\nInvalid choice! Please enter a number between 0 - 6.");
                    Console.WriteLine("Press any key to continue...");
                    Console.ReadKey();
                    break;
            }
        }
    }
    
    // PRODUCTS 
  
    static async Task ShowProducts(string connectionString, List<(string Product, int Quantity, decimal Price)> cart)
    {
        while (true) 
        {
            Console.Clear();
            Console.WriteLine("=== PRODUCTS ===\n");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                await conn.OpenAsync();

                string query = @"
        SELECT p.ProductID, p.Name, p.Price, 
               c.Name AS CategoryName, 
               s.Name AS SupplierName, 
               p.StockQuantity
        FROM Product p
        JOIN Category c ON p.CategoryID = c.CategoryID
        JOIN Supplier s ON p.SupplierID = s.SupplierID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    Console.WriteLine(
                        $"{"ID",-4} {"Name",-22} {"Price",8} {"Category",-14} {"Supplier",-10} {"Stock",6}"
                    );
                    Console.WriteLine(new string('-', 70));

                    while (await reader.ReadAsync())
                    {
                        Console.WriteLine(
                            $"{reader["ProductID"],-4} " +
                            $"{reader["Name"],-22} " +
                            $"{Convert.ToDecimal(reader["Price"]),8:0} kr " +
                            $"{reader["CategoryName"],-14} " +
                            $"{reader["SupplierName"],-10} " +
                            $"{reader["StockQuantity"],6}"
                        );
                    }
                }
            }

            Console.Write("\nEnter product ID to add to cart (or 0 to go back): ");
            string input = Console.ReadLine();

            if (input == "0") break; 

            if (int.TryParse(input, out int productId))
            {
                await AddToCart(connectionString, productId, cart);
               
            }
            else
            {
                Console.WriteLine("Invalid input. Press any key to continue...");
                Console.ReadKey();
            }
        }
    }

    static async Task AddToCart(string connectionString, int productId, List<(string Product, int Quantity, decimal Price)> cart)
    {
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();

            string query = "SELECT Name, Price FROM Product WHERE ProductID=@id";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@id", productId);
                var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    string name = reader["Name"].ToString();
                    decimal price = Convert.ToDecimal(reader["Price"]);

                    
                    if (name.ToLower().Contains("hoodie"))
                    {
                        price *= 0.8m;
                        Console.WriteLine("20% off Hoodie applied!");
                    }

                    Console.Write($"Enter quantity for {name}: ");
                    int qty = int.Parse(Console.ReadLine());

                    
                    var item = cart.Find(x => x.Product == name);
                    if (item.Product != null)
                    {
                        cart.Remove(item);
                        cart.Add((item.Product, item.Quantity + qty, item.Price));
                    }
                    else
                    {
                        cart.Add((name, qty, price));
                    }

                    Console.WriteLine($"{qty} x {name} added to cart!");

                    
                    if (name.ToLower().Contains("cap"))
                    {
                        var capItem = cart.Find(x => x.Product.ToLower().Contains("cap"));
                        if (capItem.Quantity >= 2)
                        {
                            cart.Remove(capItem);
                            cart.Add((capItem.Product, capItem.Quantity + 1, capItem.Price));
                            Console.WriteLine("Buy 2 Caps, get 1 free applied!");
                        }
                    }
                }
                else
                {
                    Console.WriteLine("Product not found.");
                }
            }
        }
        
    }

    // CATEGORIES 

    static async Task ShowCategories(string connectionString)
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("=== CATEGORIES ===\n");

            List<int> ids = new List<int>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                await conn.OpenAsync();

                string sql = "SELECT CategoryID, Name FROM Category";
                SqlCommand cmd = new SqlCommand(sql, conn);
                SqlDataReader r = await cmd.ExecuteReaderAsync();

                while (await r.ReadAsync())
                {
                    int id = (int)r["CategoryID"];
                    string name = r["Name"].ToString();

                    ids.Add(id);
                    Console.WriteLine(id + ". " + name);
                }

                r.Close();
            }

            Console.Write("\nEnter category ID (0 to go back): ");
            string input = Console.ReadLine();

            if (input == "0")
                break;

            if (int.TryParse(input, out int catId) && ids.Contains(catId))
            {
                await ShowProductsInCategory(connectionString, catId);
            }
            else
            {
                Console.WriteLine("Invalid input. Press any key...");
                Console.ReadKey();
            }
        }
    }

    static async Task ShowProductsInCategory(string connectionString, int categoryId)
    {
        Console.Clear();

        string categoryName = "";

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();

           
            SqlCommand cmdName = new SqlCommand(
                "SELECT Name FROM Category WHERE CategoryID=@id", conn);
            cmdName.Parameters.AddWithValue("@id", categoryId);

            object result = await cmdName.ExecuteScalarAsync();
            if (result != null)
                categoryName = result.ToString();

            Console.WriteLine("=== " + categoryName.ToUpper() + " ===\n");

            
            string sql = "SELECT Name, Price, StockQuantity FROM Product WHERE CategoryID=@id";
            SqlCommand cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", categoryId);

            SqlDataReader r = await cmd.ExecuteReaderAsync();

            bool found = false;

            while (await r.ReadAsync())
            {
                found = true;
                string name = r["Name"].ToString();
                decimal price = (decimal)r["Price"];
                int stock = (int)r["StockQuantity"];

                Console.WriteLine(name + " - " + price + " kr | Stock: " + stock);
            }

            if (!found)
                Console.WriteLine("No products in this category yet.");

            r.Close();
        }

        Console.WriteLine("\nPress any key to go back...");
        Console.ReadKey();
    }

    static async Task ShowFeaturedProducts(string connectionString)
    {
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();

            string sql = @"
            SELECT TOP 3 Name, Price
            FROM Product
            WHERE Featured = 1";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataReader r = await cmd.ExecuteReaderAsync())
            {
                Console.WriteLine("⭐ FEATURED PRODUCTS ⭐\n");

                bool any = false;

                while (await r.ReadAsync())
                {
                    any = true;
                    Console.WriteLine(
                        $"- {r["Name"]} ({Convert.ToDecimal(r["Price"]):0.00} kr)"
                    );
                }

                if (!any)
                    Console.WriteLine("No featured products yet.");

                Console.WriteLine("\n----------------------------------------");
            }
        }
    }

    static async Task SelectFeaturedProducts(string connectionString)
    {
        Console.Clear();
        Console.WriteLine("=== SELECT FEATURED PRODUCTS ===\n");

        List<int> ids = new List<int>();

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();

            // Hämta produkter
            string sql = "SELECT ProductID, Name, Price FROM Product ORDER BY Name";
            SqlCommand cmd = new SqlCommand(sql, conn);
            SqlDataReader r = await cmd.ExecuteReaderAsync();

            while (await r.ReadAsync())
            {
                int id = (int)r["ProductID"];
                string name = r["Name"].ToString();
                decimal price = (decimal)r["Price"];

                ids.Add(id);
                Console.WriteLine(id + ". " + name + " - " + price + " kr");
            }

            r.Close();

            Console.WriteLine("\nEnter up to 3 product IDs (comma separated): ");
            string input = Console.ReadLine();

            
            string[] parts = input.Split(',');
            List<int> chosen = new List<int>();

            foreach (string p in parts)
            {
                if (int.TryParse(p.Trim(), out int num))
                {
                    if (ids.Contains(num))
                    {
                        chosen.Add(num);
                        if (chosen.Count == 3)
                            break;
                    }
                }
            }

            if (chosen.Count == 0)
            {
                Console.WriteLine("No valid products selected. Press any key...");
                Console.ReadKey();
                return;
            }

            
            SqlCommand reset = new SqlCommand("UPDATE Product SET Featured = 0", conn);
            await reset.ExecuteNonQueryAsync();

           
            foreach (int id in chosen)
            {
                SqlCommand up = new SqlCommand("UPDATE Product SET Featured = 1 WHERE ProductID=@id", conn);
                up.Parameters.AddWithValue("@id", id);
                await up.ExecuteNonQueryAsync();
            }

            Console.WriteLine("\nFeatured products updated!");
            Console.WriteLine("Press any key...");
            Console.ReadKey();
        }
    }





    // BEST SELLER 

    static void ShowBestSeller(string connectionString)
    {
        Console.Clear();
        Console.WriteLine("=== BEST-SELLING PRODUCT ===\n");

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            conn.Open();

            string query = @"
        SELECT TOP 1 p.Name, SUM(ol.Quantity) AS TotalSold
        FROM OrderLine ol
        JOIN Product p ON ol.ProductID = p.ProductID
        GROUP BY p.Name
        ORDER BY TotalSold DESC";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    Console.WriteLine($"{reader["Name"]} (sold: {reader["TotalSold"]} pcs)");
                }
                else
                {
                    Console.WriteLine("No sales yet.");
                }
            }
        }

        Console.WriteLine("\nPress any key to continue...");
        Console.ReadKey();
    }


    // CART 

    static void ShowCart(List<(string Product, int Quantity, decimal Price)> cart)
    {
        Console.Clear();
        Console.WriteLine("=== YOUR CART ===\n");

        decimal total = 0;

        
        for (int i = 0; i < cart.Count; i++)
        {
            var item = cart[i];
            Console.WriteLine($"{i + 1}. {item.Product} x{item.Quantity} = {item.Price * item.Quantity} kr");
            total += item.Price * item.Quantity;
        }

        Console.WriteLine($"\nTOTAL: {total} kr");

    
        Console.WriteLine("\nOptions:");
        Console.WriteLine("1. Change quantity");
        Console.WriteLine("2. Remove item");
        Console.WriteLine("0. Back");

        string option = Console.ReadLine();

        if (option == "1")
        {
            Console.Write("Enter item number to change quantity: ");
            int num = int.Parse(Console.ReadLine()) - 1;
            if (num >= 0 && num < cart.Count)
            {
                Console.Write("Enter new quantity: ");
                int qty = int.Parse(Console.ReadLine());
                cart[num] = (cart[num].Product, qty, cart[num].Price);
                Console.WriteLine("Quantity updated!");
            }
            else
            {
                Console.WriteLine("Invalid item number.");
            }
            Console.ReadKey();
        }
        else if (option == "2")
        {
            Console.Write("Enter item number to remove: ");
            int num = int.Parse(Console.ReadLine()) - 1;
            if (num >= 0 && num < cart.Count)
            {
                cart.RemoveAt(num);
                Console.WriteLine("Item removed!");
            }
            else
            {
                Console.WriteLine("Invalid item number.");
            }
            Console.ReadKey();
        }
    }

    // CHECKOUT 
  
    static async Task Checkout(string connectionString, List<(string Product, int Quantity, decimal Price)> cart)
    {
        Console.Clear();
        Console.WriteLine("=== CHECKOUT ===\n");

        if (cart.Count == 0)
        {
            Console.WriteLine("Your cart is empty.");
            Console.ReadKey();
            return;
        }

        Console.Write("Enter your CustomerID: ");
        if (!int.TryParse(Console.ReadLine(), out int customerId))
        {
            Console.WriteLine("Invalid CustomerID.");
            Console.ReadKey();
            return;
        }

        
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();
            string selectCustomer = "SELECT Name, Email FROM Customer WHERE CustomerID=@cid";
            using (SqlCommand cmd = new SqlCommand(selectCustomer, conn))
            {
                cmd.Parameters.AddWithValue("@cid", customerId);
                var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                    Console.WriteLine($"\nCustomer: {reader["Name"]}, Email: {reader["Email"]}");
                else
                {
                    Console.WriteLine("No customer found.");
                    return;
                }
                reader.Close();
            }
        }

        
        Console.WriteLine("\nChoose shipping:\n1. Standard (50 kr)\n2. Express (100 kr)");
        int ship = int.Parse(Console.ReadLine());
        decimal shippingCost = ship == 1 ? 50 : 100;
        string shippingOption = ship == 1 ? "Standard" : "Express";

       
        Console.WriteLine("\nChoose payment:\n1. Card\n2. Swish");
        string paymentMethod = int.Parse(Console.ReadLine()) == 1 ? "Card" : "Swish";

        Console.WriteLine("\nOrder summary:");
        decimal subtotal = 0;
        decimal savings = 0;

        foreach (var item in cart)
        {
            decimal lineTotal = item.Price * item.Quantity;
            string offerNote = "";

            
            if (item.Product.ToLower().Contains("hoodie"))
            {
                offerNote = "(20% off applied)";
                decimal originalPrice = (item.Price / 0.8m) * item.Quantity;
                savings += originalPrice - lineTotal;
            }

            
            if (item.Product.ToLower().Contains("cap") && item.Quantity >= 3)
            {
                offerNote = "(Buy 2 get 1 free applied)";
                savings += item.Price;
            }

            Console.WriteLine($"{item.Product} x{item.Quantity} = {lineTotal:0.00} kr {offerNote}");
            subtotal += lineTotal;
        }

        
        if (subtotal >= 500) shippingCost = 0;

        Console.WriteLine($"\nSubtotal: {subtotal:0.00} kr");
        Console.WriteLine($"Shipping: {shippingCost:0.00} kr");
        Console.WriteLine($"Total: {subtotal + shippingCost:0.00} kr");

        if (savings > 0)
            Console.WriteLine($"You saved: {savings:0.00} kr thanks to offers!");

        
        Console.Write("\nConfirm order? (y/n): ");
        if (Console.ReadLine()?.ToLower() != "y") return;

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();

           
            string insertOrder = @"
        INSERT INTO [Order] (CustomerID, OrderDate, Status, ShippingOption, PaymentMethod)
        OUTPUT INSERTED.OrderID
        VALUES (@cid, GETDATE(), 'Pending', @ship, @pay);";

            int orderId;
            using (SqlCommand cmd = new SqlCommand(insertOrder, conn))
            {
                cmd.Parameters.AddWithValue("@cid", customerId);
                cmd.Parameters.AddWithValue("@ship", shippingOption);
                cmd.Parameters.AddWithValue("@pay", paymentMethod);
                orderId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            
            foreach (var item in cart)
            {
                
                int productId;
                using (SqlCommand getProductId = new SqlCommand("SELECT ProductID FROM Product WHERE Name=@name", conn))
                {
                    getProductId.Parameters.AddWithValue("@name", item.Product);
                    var result = await getProductId.ExecuteScalarAsync();
                    if (result == null)
                    {
                        Console.WriteLine($"Product {item.Product} not found in database!");
                        continue; // hoppa över istället för att krascha
                    }
                    productId = Convert.ToInt32(result);
                }

                string insertLine = "INSERT INTO OrderLine (OrderID, ProductID, Quantity) VALUES (@oid, @pid, @qty);";
                using (SqlCommand cmd = new SqlCommand(insertLine, conn))
                {
                    cmd.Parameters.AddWithValue("@oid", orderId);
                    cmd.Parameters.AddWithValue("@pid", productId);
                    cmd.Parameters.AddWithValue("@qty", item.Quantity);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }

       
        Console.WriteLine("\nOrder placed successfully!");
        Console.ReadKey();

       
        cart.Clear();
    }


    // ADMIN 

    static async Task AdminMenu(string connectionString)
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("=== ADMIN MENU ===\n");
            Console.WriteLine("1. Add category");
            Console.WriteLine("2. Add product");
            Console.WriteLine("3. Remove category");   
            Console.WriteLine("4. Remove product");   
            Console.WriteLine("5. View all customers");
            Console.WriteLine("6. View all orders");
            Console.WriteLine("7. Select featured products");
            Console.WriteLine("0. Back to main menu");
            Console.Write("\nChoose an option: ");
        

        string choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    await AddCategory(connectionString);
                    break;

                case "2":
                    await AddProduct(connectionString);
                    break;

                case "3":
                    await RemoveCategory(connectionString);   
                    break;

                case "4":
                    RemoveProduct(connectionString);    
                    break;

                case "5":
                    ViewCustomers(connectionString);
                    break;

                case "6":
                    ViewOrders(connectionString);
                    break;

                case "7":
                    await SelectFeaturedProducts(connectionString);
                    break;

                case "0":
                    return;

                default:
                    Console.WriteLine("\nInvalid choice! Press any key to try again...");
                    Console.ReadKey();
                    break;
            }

        }
    }




    static async Task AddProduct(string connectionString)
    {
        Console.Clear();
        Console.WriteLine("=== ADD PRODUCT ===\n");

       
        Console.Write("Enter product name: ");
        string name = Console.ReadLine();

       
        Console.Write("Enter price: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal price))
        {
            Console.WriteLine("Invalid price.");
            Console.ReadKey();
            return;
        }

        
        int categoryId;
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();
            string sql = "SELECT CategoryID, Name FROM Category";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataReader r = await cmd.ExecuteReaderAsync())
            {
                while (await r.ReadAsync())
                    Console.WriteLine($"{r["CategoryID"]}. {r["Name"]}");
            }
        }
        Console.Write("Enter category ID: ");
        if (!int.TryParse(Console.ReadLine(), out categoryId))
        {
            Console.WriteLine("Invalid category ID.");
            Console.ReadKey();
            return;
        }

      
        int supplierId;
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();
            string sql = "SELECT SupplierID, Name FROM Supplier";
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataReader r = await cmd.ExecuteReaderAsync())
            {
                while (await r.ReadAsync())
                    Console.WriteLine($"{r["SupplierID"]}. {r["Name"]}");
            }
        }
        Console.Write("Enter supplier ID: ");
        if (!int.TryParse(Console.ReadLine(), out supplierId))
        {
            Console.WriteLine("Invalid supplier ID.");
            Console.ReadKey();
            return;
        }

      
        Console.Write("Enter stock quantity: ");
        if (!int.TryParse(Console.ReadLine(), out int stock))
        {
            Console.WriteLine("Invalid stock quantity.");
            Console.ReadKey();
            return;
        }

        
        Console.Write("\nMark as featured product for homepage? (y/n): ");
        string input = Console.ReadLine()?.ToLower();
        bool isFeatured = input == "y";

        
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();
            string insert = @"
            INSERT INTO Product (Name, Price, CategoryID, SupplierID, StockQuantity, Featured) 
            VALUES (@n, @p, @c, @s, @q, @f)";
            using (SqlCommand cmd = new SqlCommand(insert, conn))
            {
                cmd.Parameters.AddWithValue("@n", name);
                cmd.Parameters.AddWithValue("@p", price);
                cmd.Parameters.AddWithValue("@c", categoryId);
                cmd.Parameters.AddWithValue("@s", supplierId);
                cmd.Parameters.AddWithValue("@q", stock);
                cmd.Parameters.AddWithValue("@f", isFeatured ? 1 : 0); 
                int rows = await cmd.ExecuteNonQueryAsync();
                Console.WriteLine(rows > 0 ? "\nProduct added successfully!" : "\nFailed to add product.");
            }
        }

        Console.WriteLine("\nPress any key to continue...");
        Console.ReadKey();
    }






    static void RemoveProduct(string connectionString)
    {
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            conn.Open();

           
            string list = "SELECT ProductID, Name, Price FROM Product";
            using (SqlCommand cmd = new SqlCommand(list, conn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                Console.WriteLine("\n=== PRODUCTS ===");
                while (r.Read())
                    Console.WriteLine($"{r["ProductID"]}. {r["Name"]} - {r["Price"]} kr");
            }

            Console.Write("\nEnter ProductID to remove: ");

            if (!int.TryParse(Console.ReadLine(), out int id))
            {
                Console.WriteLine("Invalid ID");
                return;
            }

            
            var delLines = new SqlCommand("DELETE FROM OrderLine WHERE ProductID=@id", conn);
            delLines.Parameters.AddWithValue("@id", id);
            delLines.ExecuteNonQuery();

            
            var delete = new SqlCommand("DELETE FROM Product WHERE ProductID=@id", conn);
            delete.Parameters.AddWithValue("@id", id);

            int rows = delete.ExecuteNonQuery();

            Console.WriteLine(rows > 0 ? "Product removed!" : "No product found.");
        }
    }




    static void ViewOrders(string connectionString)
    {
        Console.Clear();
        Console.WriteLine("=== ALL ORDERS ===\n");

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            conn.Open();

            string query = @"
            SELECT o.OrderID, o.CustomerID, o.OrderDate, p.Name AS ProductName, ol.Quantity
            FROM [Order] o
            JOIN OrderLine ol ON o.OrderID = ol.OrderID
            JOIN Product p ON ol.ProductID = p.ProductID
            ORDER BY o.OrderID;";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    Console.WriteLine(
                        $"Order {reader["OrderID"]} | Customer {reader["CustomerID"]} | Date {reader["OrderDate"]} | {reader["ProductName"]} x{reader["Quantity"]}"
                    );
                }
            }
        }

        Console.WriteLine("\nPress any key to continue...");
        Console.ReadKey();
    }

    static void ViewCustomers(string connectionString)
    {
  
        Console.Clear();
        Console.WriteLine("=== ALL CUSTOMERS ===\n");

       
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
           
            conn.Open();

           
            string query = "SELECT CustomerID, Name, Email FROM Customer";

            
            using (SqlCommand cmd = new SqlCommand(query, conn))
            
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
               
                while (reader.Read())
                {
                  
                    Console.WriteLine(
                        $"ID: {reader["CustomerID"]} | Name: {reader["Name"]} | Email: {reader["Email"]}"
                    );
                }
            }
        }

    
        Console.WriteLine("\nPress any key to continue...");
        Console.ReadKey();
    }


    static async Task AddCategory(string connectionString)
    {
        Console.Clear();
        Console.WriteLine("=== ADD CATEGORY ===\n");

        Console.Write("Enter category name: ");
        string categoryName = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(categoryName))
        {
            Console.WriteLine("Category name cannot be empty!");
            Console.ReadKey();
            return;
        }

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();

          
            string checkSql = "SELECT COUNT(*) FROM Category WHERE Name=@name";
            using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
            {
                checkCmd.Parameters.AddWithValue("@name", categoryName);
                int count = (int)await checkCmd.ExecuteScalarAsync();
                if (count > 0)
                {
                    Console.WriteLine("Category already exists!");
                    Console.ReadKey();
                    return;
                }
            }

            
            string insertSql = "INSERT INTO Category (Name) VALUES (@name)";
            using (SqlCommand cmd = new SqlCommand(insertSql, conn))
            {
                cmd.Parameters.AddWithValue("@name", categoryName);
                await cmd.ExecuteNonQueryAsync();
            }
        }

        Console.WriteLine($"\nCategory '{categoryName}' added successfully!");
        Console.ReadKey();
    }

    static async Task RemoveCategory(string connectionString)
    {
        Console.Clear();
        Console.WriteLine("=== REMOVE CATEGORY ===\n");

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            await conn.OpenAsync();

            
            string listSql = "SELECT CategoryID, Name FROM Category";
            using (SqlCommand cmd = new SqlCommand(listSql, conn))
            using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
            {
                Console.WriteLine("Available categories:");
                while (await reader.ReadAsync())
                {
                    Console.WriteLine($"{reader["CategoryID"]}. {reader["Name"]}");
                }
            }

            Console.Write("\nEnter the CategoryID to remove: ");
            if (!int.TryParse(Console.ReadLine(), out int categoryId))
            {
                Console.WriteLine("Invalid input.");
                Console.ReadKey();
                return;
            }

            
            string deleteSql = "DELETE FROM Category WHERE CategoryID=@id";
            using (SqlCommand cmd = new SqlCommand(deleteSql, conn))
            {
                cmd.Parameters.AddWithValue("@id", categoryId);
                int rows = await cmd.ExecuteNonQueryAsync();
                Console.WriteLine(rows > 0 ? "\nCategory removed successfully!" : "\nNo category found with that ID.");
            }
        }

        Console.WriteLine("\nPress any key to continue...");
        Console.ReadKey();
    }

}

