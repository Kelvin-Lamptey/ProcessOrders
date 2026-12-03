using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ProcessOrders.Models;

namespace ProcessOrders.Services
{
    public class CustomerSummary
    {
        public string CustomerName { get; set; }
        public int OrderCount { get; set; }
        public decimal TotalSpent { get; set; }
    }

    public class DailySalesSummary
    {
        public DateTime Date { get; set; }
        public int OrderCount { get; set; }
        public decimal TotalSales { get; set; }
    }

    public class ProductSummary
    {
        public string ProductName { get; set; }
        public int UnitsSold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class OrderReportService
    {
        public List<CustomerSummary> GetTopCustomers(List<Order> orders, int topCount)
        {
            if (orders == null || orders.Count == 0)
            {
                return new List<CustomerSummary>();
            }

            return orders
                .GroupBy(o => o.CustomerName, StringComparer.OrdinalIgnoreCase)
                .Select(g => new CustomerSummary
                {
                    CustomerName = g.First().CustomerName,
                    OrderCount = g.Count(),
                    TotalSpent = g.Sum(x => x.FinalTotal)
                })
                .OrderByDescending(c => c.TotalSpent)
                .ThenBy(c => c.CustomerName)
                .Take(topCount)
                .ToList();
        }

        public List<DailySalesSummary> GetSalesPerDay(List<Order> orders)
        {
            if (orders == null || orders.Count == 0)
            {
                return new List<DailySalesSummary>();
            }

            return orders
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new DailySalesSummary
                {
                    Date = g.Key,
                    OrderCount = g.Count(),
                    TotalSales = g.Sum(x => x.FinalTotal)
                })
                .OrderBy(d => d.Date)
                .ToList();
        }

        public List<ProductSummary> GetTopProducts(List<Order> orders, int topCount)
        {
            if (orders == null || orders.Count == 0)
            {
                return new List<ProductSummary>();
            }

            return orders
                .SelectMany(o => o.Items)
                .GroupBy(i => i.ProductName, StringComparer.OrdinalIgnoreCase)
                .Select(g => new ProductSummary
                {
                    ProductName = g.First().ProductName,
                    UnitsSold = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.LineTotal)
                })
                .OrderByDescending(p => p.Revenue)
                .ThenBy(p => p.ProductName)
                .Take(topCount)
                .ToList();
        }

        public string BuildReportText(List<Order> orders, List<string> warnings)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("==========================================");
            sb.AppendLine("         ORDER PROCESSING REPORT");
            sb.AppendLine("==========================================");
            sb.AppendLine("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine();

            int validCount = orders != null ? orders.Count : 0;
            int warningCount = warnings != null ? warnings.Count : 0;

            decimal totalRevenue = validCount > 0 ? orders.Sum(o => o.FinalTotal) : 0m;
            decimal totalDiscounts = validCount > 0 ? orders.Sum(o => o.DiscountAmount) : 0m;
            int totalItems = validCount > 0 ? orders.SelectMany(o => o.Items).Sum(i => i.Quantity) : 0;
            decimal avgOrder = validCount > 0 ? orders.Average(o => o.FinalTotal) : 0m;

            sb.AppendLine("--- SUMMARY ---");
            sb.AppendLine("Valid Orders Processed : " + validCount);
            sb.AppendLine("Data Warnings / Skipped: " + warningCount);
            sb.AppendLine("Total Items Sold       : " + totalItems);
            sb.AppendLine("Total Discounts Given  : $" + totalDiscounts.ToString("F2"));
            sb.AppendLine("Total Revenue          : $" + totalRevenue.ToString("F2"));
            sb.AppendLine("Average Order Value    : $" + avgOrder.ToString("F2"));
            sb.AppendLine();

            sb.AppendLine("--- PROCESSED ORDERS ---");
            if (validCount == 0)
            {
                sb.AppendLine("No valid orders to display.");
            }
            else
            {
                foreach (Order order in orders.OrderBy(o => o.OrderDate))
                {
                    sb.AppendLine(
                        order.OrderId + " | " +
                        order.OrderDate.ToString("yyyy-MM-dd") + " | " +
                        order.CustomerName + " (" + order.CustomerTier + ") | " +
                        "Subtotal: $" + order.Subtotal.ToString("F2") + " | " +
                        "Discount: $" + order.DiscountAmount.ToString("F2") + " | " +
                        "Total: $" + order.FinalTotal.ToString("F2") + " | " +
                        "Rules: " + order.AppliedRules
                    );
                }
            }
            sb.AppendLine();

            sb.AppendLine("--- TOP CUSTOMERS ---");
            List<CustomerSummary> topCustomers = GetTopCustomers(orders, 5);
            if (topCustomers.Count == 0)
            {
                sb.AppendLine("No customer data available.");
            }
            else
            {
                int rank = 1;
                foreach (CustomerSummary cust in topCustomers)
                {
                    sb.AppendLine(rank + ". " + cust.CustomerName + " - " + cust.OrderCount + " order(s), Total: $" + cust.TotalSpent.ToString("F2"));
                    rank++;
                }
            }
            sb.AppendLine();

            sb.AppendLine("--- SALES PER DAY ---");
            List<DailySalesSummary> dailySales = GetSalesPerDay(orders);
            if (dailySales.Count == 0)
            {
                sb.AppendLine("No daily sales data available.");
            }
            else
            {
                foreach (DailySalesSummary day in dailySales)
                {
                    sb.AppendLine(day.Date.ToString("yyyy-MM-dd") + " : " + day.OrderCount + " order(s), Sales: $" + day.TotalSales.ToString("F2"));
                }
            }
            sb.AppendLine();

            sb.AppendLine("--- TOP PRODUCTS (PRE-DISCOUNT) ---");
            List<ProductSummary> topProducts = GetTopProducts(orders, 5);
            if (topProducts.Count == 0)
            {
                sb.AppendLine("No product data available.");
            }
            else
            {
                foreach (ProductSummary prod in topProducts)
                {
                    sb.AppendLine(prod.ProductName + " : " + prod.UnitsSold + " unit(s), $" + prod.Revenue.ToString("F2"));
                }
            }

            if (warnings != null && warnings.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("--- DATA WARNINGS ---");
                foreach (string w in warnings)
                {
                    sb.AppendLine("- " + w);
                }
            }

            return sb.ToString();
        }

        public bool SaveReportToFile(string filePath, string reportText)
        {
            try
            {
                File.WriteAllText(filePath, reportText);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Could not save report to file: " + ex.Message);
                return false;
            }
        }
    }
}
