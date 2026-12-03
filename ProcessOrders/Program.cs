using System;
using System.IO;
using ProcessOrders.Services;

namespace ProcessOrders
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string inputFile = "orders.json";
            string outputFile = "report.txt";

            if (args != null && args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
            {
                inputFile = args[0];
            }

            if (args != null && args.Length > 1 && !string.IsNullOrWhiteSpace(args[1]))
            {
                outputFile = args[1];
            }

            // If running from IDE, look in current directory first, then project root
            if (!File.Exists(inputFile))
            {
                string fallbackPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "orders.json");
                if (File.Exists(fallbackPath))
                {
                    inputFile = fallbackPath;
                }
            }

            OrderLoader loader = new OrderLoader();
            LoadResult loadResult = loader.LoadFromFile(inputFile);

            OrderPricingService pricingService = new OrderPricingService();
            pricingService.ApplyPricingRules(loadResult.Orders);

            OrderReportService reportService = new OrderReportService();
            string reportText = reportService.BuildReportText(loadResult.Orders, loadResult.Warnings);

            Console.WriteLine(reportText);

            bool saved = reportService.SaveReportToFile(outputFile, reportText);
            if (saved)
            {
                Console.WriteLine("Report saved to: " + Path.GetFullPath(outputFile));
            }
        }
    }
}
