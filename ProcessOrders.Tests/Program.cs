using System;
using System.Collections.Generic;
using System.IO;
using ProcessOrders.Models;
using ProcessOrders.Services;

namespace ProcessOrders.Tests
{
    internal class Program
    {
        private static int passed = 0;
        private static int failed = 0;

        static int Main(string[] args)
        {
            RunTest("Standard order total calculation", TestStandardOrderCalculation);
            RunTest("Bulk qty and SAVE20 promo pricing rules", TestBulkAndPromoPricingRules);
            RunTest("VIP and large order pricing rules", TestVipAndLargeOrderRules);
            RunTest("Missing file and invalid JSON handled safely", TestInvalidJsonAndMissingFileHandledSafely);
            RunTest("Bad order fields skipped safely", TestBadOrderFieldsAreSkippedSafely);
            RunTest("LINQ top customers and sales per day", TestLinqTopCustomersAndSalesPerDay);
            RunTest("Save report to file", TestSaveReportToFile);

            Console.WriteLine();
            Console.WriteLine("Tests finished. Passed: " + passed + ", Failed: " + failed);
            return failed == 0 ? 0 : 1;
        }

        private static void RunTest(string name, Action testMethod)
        {
            try
            {
                testMethod();
                passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!Equals(expected, actual))
            {
                throw new Exception(message + " (Expected: " + expected + ", Actual: " + actual + ")");
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void TestStandardOrderCalculation()
        {
            Order order = new Order
            {
                OrderId = "T-1",
                CustomerName = "Sam",
                OrderDate = new DateTime(2026, 12, 1)
            };
            order.Items.Add(new OrderItem { ProductName = "Pen", Quantity = 2, UnitPrice = 5.00m });
            order.Items.Add(new OrderItem { ProductName = "Book", Quantity = 1, UnitPrice = 20.00m });

            OrderPricingService pricing = new OrderPricingService();
            pricing.CalculateOrderTotals(order);

            AssertEqual(30.00m, order.Subtotal, "Subtotal mismatch");
            AssertEqual(0.00m, order.DiscountAmount, "Discount should be 0");
            AssertEqual(30.00m, order.FinalTotal, "Final total mismatch");
        }

        private static void TestBulkAndPromoPricingRules()
        {
            Order order = new Order
            {
                OrderId = "T-2",
                CustomerName = "Alex",
                PromoCode = "SAVE20",
                OrderDate = new DateTime(2026, 12, 1)
            };
            order.Items.Add(new OrderItem { ProductName = "Hub", Quantity = 5, UnitPrice = 30.00m });

            OrderPricingService pricing = new OrderPricingService();
            pricing.CalculateOrderTotals(order);

            // Subtotal = 150, Bulk 10% = 15, SAVE20 = 20 -> Total discount = 35, Final = 115
            AssertEqual(150.00m, order.Subtotal, "Subtotal mismatch");
            AssertEqual(35.00m, order.DiscountAmount, "Discount mismatch");
            AssertEqual(115.00m, order.FinalTotal, "Final total mismatch");
        }

        private static void TestVipAndLargeOrderRules()
        {
            Order order = new Order
            {
                OrderId = "T-3",
                CustomerName = "Nina",
                CustomerTier = "VIP",
                OrderDate = new DateTime(2026, 12, 2)
            };
            order.Items.Add(new OrderItem { ProductName = "Monitor", Quantity = 1, UnitPrice = 300.00m });

            OrderPricingService pricing = new OrderPricingService();
            pricing.CalculateOrderTotals(order);

            // Subtotal = 300, VIP 10% = 30, Large order 5% = 15 -> Discount = 45, Final = 255
            AssertEqual(300.00m, order.Subtotal, "Subtotal mismatch");
            AssertEqual(45.00m, order.DiscountAmount, "Discount mismatch");
            AssertEqual(255.00m, order.FinalTotal, "Final total mismatch");
        }

        private static void TestInvalidJsonAndMissingFileHandledSafely()
        {
            OrderLoader loader = new OrderLoader();

            LoadResult missingFile = loader.LoadFromFile("does_not_exist_123.json");
            AssertEqual(0, missingFile.Orders.Count, "Should return 0 orders for missing file");
            AssertTrue(missingFile.Warnings.Count > 0, "Should log warning for missing file");

            LoadResult badJson = loader.LoadFromJson("{ not valid json !!!");
            AssertEqual(0, badJson.Orders.Count, "Should return 0 orders for invalid JSON");
            AssertTrue(badJson.Warnings.Count > 0, "Should log warning for invalid JSON");
        }

        private static void TestBadOrderFieldsAreSkippedSafely()
        {
            string json = "[" +
                "{\"OrderId\":\"O1\",\"CustomerName\":\"\",\"OrderDate\":\"2026-12-01\",\"Items\":[{\"ProductName\":\"A\",\"Quantity\":1,\"UnitPrice\":10}]}," +
                "{\"OrderId\":\"O2\",\"CustomerName\":\"Bob\",\"OrderDate\":\"bad-date\",\"Items\":[{\"ProductName\":\"A\",\"Quantity\":1,\"UnitPrice\":10}]}," +
                "{\"OrderId\":\"O3\",\"CustomerName\":\"Bob\",\"OrderDate\":\"2026-12-01\",\"Items\":[{\"ProductName\":\"Bad\",\"Quantity\":-1,\"UnitPrice\":10},{\"ProductName\":\"Good\",\"Quantity\":2,\"UnitPrice\":15}]}" +
                "]";

            OrderLoader loader = new OrderLoader();
            LoadResult res = loader.LoadFromJson(json);

            AssertEqual(1, res.Orders.Count, "Only O3 should be loaded");
            AssertEqual("O3", res.Orders[0].OrderId, "Loaded order should be O3");
            AssertEqual(1, res.Orders[0].Items.Count, "Only valid item in O3 should remain");
            AssertTrue(res.Warnings.Count >= 3, "Should record warnings for skipped orders and item");
        }

        private static void TestLinqTopCustomersAndSalesPerDay()
        {
            List<Order> orders = new List<Order>
            {
                new Order { OrderId = "1", CustomerName = "Alice", OrderDate = new DateTime(2026, 12, 1), FinalTotal = 50m },
                new Order { OrderId = "2", CustomerName = "Bob", OrderDate = new DateTime(2026, 12, 1), FinalTotal = 120m },
                new Order { OrderId = "3", CustomerName = "Alice", OrderDate = new DateTime(2026, 12, 2), FinalTotal = 90m }
            };

            OrderReportService reports = new OrderReportService();
            List<CustomerSummary> top = reports.GetTopCustomers(orders, 2);
            List<DailySalesSummary> daily = reports.GetSalesPerDay(orders);

            AssertEqual(2, top.Count, "Top customers count mismatch");
            AssertEqual("Alice", top[0].CustomerName, "Alice should be #1 customer");
            AssertEqual(140m, top[0].TotalSpent, "Alice total spent mismatch");

            AssertEqual(2, daily.Count, "Daily sales count mismatch");
            AssertEqual(170m, daily[0].TotalSales, "Dec 1 sales mismatch");
            AssertEqual(90m, daily[1].TotalSales, "Dec 2 sales mismatch");
        }

        private static void TestSaveReportToFile()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "process_orders_test_report.txt");
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }

            OrderReportService reports = new OrderReportService();
            bool saved = reports.SaveReportToFile(tempFile, "Sample test report");

            AssertTrue(saved, "SaveReportToFile should return true");
            AssertTrue(File.Exists(tempFile), "Report file should exist on disk");
            AssertEqual("Sample test report", File.ReadAllText(tempFile), "File content mismatch");

            File.Delete(tempFile);
        }
    }
}
