using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NationalBank.Entities;

namespace NationalBank;

public class Program
{
    public static void Main()
    {
        using var db = new BankContext();
        db.Database.Migrate();

        while (true)
        {
            Console.Clear();
            ShowMenu();
            var choice = Console.ReadLine();
            if (choice == null)
                break;

            switch (choice.Trim())
            {
                case "1":
                    AddCustomer(db);
                    break;
                case "2":
                    OpenAccount(db);
                    break;
                case "3":
                    UpdateAccountStatus(db);
                    break;
                case "4":
                    RemoveAccountFromCustomer(db);
                    break;
                case "5":
                    ListCustomers(db);
                    break;
                case "0":
                    db.Database.CloseConnection();
                    Console.WriteLine("Goodbye.");
                    return;
                default:
                    PrintError("Invalid choice. Please enter a number from the menu.");
                    break;
            }

            Pause();
        }
    }

    static void ShowMenu()
    {
        Console.WriteLine("========================================");
        Console.WriteLine("    National Bank - Management");
        Console.WriteLine("========================================");
        Console.WriteLine("  1) Add a new Customer");
        Console.WriteLine("  2) Open a new Account for a Customer");
        Console.WriteLine("  3) Update Account Status (Active / Closed)");
        Console.WriteLine("  4) Remove an Account from a Customer");
        Console.WriteLine("  5) List all Customers (with accounts)");
        Console.WriteLine("  0) Exit");
        Console.WriteLine("----------------------------------------");
        Console.Write("  Enter choice: ");
    }

    static void AddCustomer(BankContext db)
    {
        Console.WriteLine("--- Add New Customer ---");
        var fullName = ReadText("Full Name      : ", v => v.Length >= 3 && v.Length <= 100, "Full name must be 3 to 100 characters.");
        if (fullName == null) return;
        var nationalId = ReadText("National ID    : ", v => v.All(char.IsDigit) && v.Length >= 8 && v.Length <= 14, "National ID must contain 8 to 14 digits.");
        if (nationalId == null) return;
        if (db.Customers.Any(c => c.NationalId == nationalId))
        {
            PrintError($"A customer with National ID {nationalId} already exists.");
            return;
        }

        var dob = ReadDate("Date of Birth  : (yyyy-MM-dd) ");
        if (dob == null) return;
        var email = ReadText("Email          : ", v => v.Contains('@') && v.Contains('.') && v.Length <= 150, "Please enter a valid email address.");
        if (email == null) return;
        var phone = ReadText("Phone          : ", v => v.All(char.IsDigit) && v.Length >= 7 && v.Length <= 15, "Phone must contain 7 to 15 digits.");
        if (phone == null) return;
        var address = ReadText("Address        : ", v => v.Length >= 3 && v.Length <= 250, "Address must be 3 to 250 characters.");
        if (address == null) return;

        Console.WriteLine("Customer Type:");
        Console.WriteLine("    1) Individual");
        Console.WriteLine("    2) Business");
        var type = ReadChoice("  Choice: ", 1, 2);
        if (type == null) return;

        var customer = new Customer
        {
            FullName = fullName,
            NationalId = nationalId,
            DateOfBirth = dob.Value,
            Email = email,
            PhoneNumber = phone,
            Address = address,
            CustomerType = (CustomerType)type.Value
        };
        db.Customers.Add(customer);
        db.SaveChanges();

        Console.WriteLine();
        PrintSuccess($"Customer created successfully. CustomerId = {customer.Id}");
    }

    static void OpenAccount(BankContext db)
    {
        Console.WriteLine("--- Open New Account ---");
        var accountNumber = ReadText("Account Number : ", v => v.Length >= 3 && v.Length <= 20 && !v.Contains(' '), "Account number must be 3 to 20 characters without spaces.");
        if (accountNumber == null) return;

        Console.WriteLine("Account Type:");
        Console.WriteLine("    1) Savings");
        Console.WriteLine("    2) Current");
        Console.WriteLine("    3) Business");
        var accountType = ReadChoice("  Choice: ", 1, 3);
        if (accountType == null) return;

        var branchCode = ReadText("Branch Code    : ", v => v.Length <= 10, "Branch code is too long.");
        if (branchCode == null) return;
        var customerId = ReadInt("Customer Id    : ");
        if (customerId == null) return;

        Console.WriteLine("Ownership Role:");
        Console.WriteLine("    1) Primary");
        Console.WriteLine("    2) CoHolder");
        var role = ReadChoice("  Choice: ", 1, 2);
        if (role == null) return;

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"Validating branch '{branchCode}' and customer #{customerId}...");
        Console.ResetColor();

        branchCode = branchCode.ToUpper();
        if (!db.Branches.Any(b => b.Code == branchCode))
        {
            PrintError($"Branch '{branchCode}' does not exist.");
            return;
        }
        if (!db.Customers.Any(c => c.Id == customerId.Value))
        {
            PrintError($"Customer #{customerId} does not exist.");
            return;
        }

        var ownership = (OwnershipType)role.Value;
        var account = db.Accounts.FirstOrDefault(a => a.AccountNumber == accountNumber);
        if (account == null)
        {
            account = new Account
            {
                AccountNumber = accountNumber,
                AccountType = (AccountType)accountType.Value,
                BranchCode = branchCode,
                OpeningDate = DateTime.Today,
                CurrentBalance = 0m
            };
            db.Accounts.Add(account);
        }
        else
        {
            if (db.CustomerAccounts.Any(ca => ca.AccountNumber == accountNumber && ca.CustomerId == customerId.Value))
            {
                PrintError($"Customer {customerId} is already linked to account '{accountNumber}'.");
                return;
            }
            if (ownership == OwnershipType.Primary && db.CustomerAccounts.Any(ca => ca.AccountNumber == accountNumber && ca.OwnershipType == OwnershipType.Primary))
            {
                PrintError($"Account '{accountNumber}' already has a primary owner. Use CoHolder instead.");
                return;
            }
        }

        db.CustomerAccounts.Add(new CustomerAccount
        {
            CustomerId = customerId.Value,
            AccountNumber = accountNumber,
            OwnershipType = ownership,
            OwnershipStartDate = DateTime.Today,
            AccountStatus = AccountStatus.Active
        });
        db.SaveChanges();

        PrintSuccess($"Account '{accountNumber}' created and linked to customer {customerId} as {ownership} owner.");
    }

    static void UpdateAccountStatus(BankContext db)
    {
        Console.WriteLine("--- Update Account Status ---");
        var accountNumber = ReadText("Account Number : ", v => v.Length > 0, "Account number is required.");
        if (accountNumber == null) return;
        var customerId = ReadInt("Customer Id    : ");
        if (customerId == null) return;

        var link = db.CustomerAccounts.Find(customerId.Value, accountNumber);
        if (link == null)
        {
            PrintError($"Customer {customerId} is not linked to account '{accountNumber}'.");
            return;
        }

        Console.WriteLine("New Status:");
        Console.WriteLine("    1) Active");
        Console.WriteLine("    2) Closed");
        var status = ReadChoice("  Choice: ", 1, 2);
        if (status == null) return;

        link.AccountStatus = (AccountStatus)status.Value;
        db.SaveChanges();
        PrintSuccess($"Status updated to {link.AccountStatus}.");
    }

    static void RemoveAccountFromCustomer(BankContext db)
    {
        Console.WriteLine("--- Remove Account From Customer ---");
        var accountNumber = ReadText("Account Number : ", v => v.Length > 0, "Account number is required.");
        if (accountNumber == null) return;
        var customerId = ReadInt("Customer Id    : ");
        if (customerId == null) return;

        var link = db.CustomerAccounts.Find(customerId.Value, accountNumber);
        if (link == null)
        {
            Console.WriteLine();
            PrintError($"Customer {customerId} is not linked to account '{accountNumber}'.");
            return;
        }

        db.CustomerAccounts.Remove(link);
        db.SaveChanges();

        Console.WriteLine();
        PrintSuccess("  Ownership link deleted.");

        var otherOwners = db.CustomerAccounts.Any(ca => ca.AccountNumber == accountNumber);
        if (!otherOwners)
        {
            var account = db.Accounts.Find(accountNumber);
            if (account != null)
            {
                db.Accounts.Remove(account);
                db.SaveChanges();
            }
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"      That was the last owner - account '{accountNumber}' was also removed.");
            Console.ResetColor();
        }
    }

    static void ListCustomers(BankContext db)
    {
        Console.WriteLine("--- All Customers ---");
        Console.WriteLine();

        var customers = db.Customers
            .Include(c => c.CustomerAccounts)
                .ThenInclude(ca => ca.Account)
                    .ThenInclude(a => a.Branch)
            .OrderBy(c => c.Id)
            .ToList();

        if (customers.Count == 0)
        {
            Console.WriteLine("  (no customers yet)");
            return;
        }

        foreach (var c in customers)
        {
            Console.WriteLine($"  #{c.Id} {c.FullName} ({c.CustomerType})");
            if (c.CustomerAccounts.Count == 0)
            {
                Console.WriteLine("      (no accounts)");
                continue;
            }
            foreach (var ca in c.CustomerAccounts)
            {
                var a = ca.Account;
                Console.WriteLine($"      {a.AccountNumber,-10} {a.AccountType,-9} Balance: {a.CurrentBalance,12:N2}  {ca.OwnershipType,-9} {ca.AccountStatus,-7} @ {a.Branch.Name}");
            }
        }
        Console.WriteLine();
    }

    static string ReadText(string prompt, Func<string, bool> isValid, string error)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (input == null)
                return null;
            input = input.Trim();
            if (input.Length > 0 && isValid(input))
                return input;
            PrintError(error + " Please try again.");
        }
    }

    static int? ReadInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (input == null)
                return null;
            if (int.TryParse(input.Trim(), out var value) && value > 0)
                return value;
            PrintError("Please enter a valid positive number.");
        }
    }

    static int? ReadChoice(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (input == null)
                return null;
            if (int.TryParse(input.Trim(), out var value) && value >= min && value <= max)
                return value;
            PrintError($"Please enter a number between {min} and {max}.");
        }
    }

    static DateTime? ReadDate(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (input == null)
                return null;
            if (DateTime.TryParseExact(input.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                && date < DateTime.Today && date > new DateTime(1900, 1, 1))
                return date;
            PrintError("Please enter a valid past date in the format yyyy-MM-dd.");
        }
    }

    static void PrintSuccess(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    static void PrintError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    static void Pause()
    {
        Console.WriteLine();
        Console.WriteLine("Press any key to return to the menu...");
        if (Console.IsInputRedirected)
            Console.ReadLine();
        else
            Console.ReadKey(true);
    }
}
