using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Web.Script.Serialization;
using ProcessOrders.Models;

namespace ProcessOrders.Services
{
    public class LoadResult
    {
        public List<Order> Orders { get; set; }
        public List<string> Warnings { get; set; }

        public LoadResult()
        {
            Orders = new List<Order>();
            Warnings = new List<string>();
        }
    }

    // Raw classes so bad JSON values like invalid dates or nulls don't crash deserialization
    internal class RawOrderData
    {
        public string OrderId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerTier { get; set; }
        public string PromoCode { get; set; }
        public string OrderDate { get; set; }
        public List<RawOrderItemData> Items { get; set; }
    }

    internal class RawOrderItemData
    {
        public string ProductName { get; set; }
        public int? Quantity { get; set; }
        public decimal? UnitPrice { get; set; }
    }

    public class OrderLoader
    {
        public LoadResult LoadFromFile(string filePath)
        {
            LoadResult result = new LoadResult();

            if (string.IsNullOrWhiteSpace(filePath))
            {
                result.Warnings.Add("File path was empty.");
                return result;
            }

            if (!File.Exists(filePath))
            {
                result.Warnings.Add("Could not find input file: " + filePath);
                return result;
            }

            string jsonText = "";
            try
            {
                jsonText = File.ReadAllText(filePath);
            }
            catch (Exception ex)
            {
                result.Warnings.Add("Failed to read file: " + ex.Message);
                return result;
            }

            return LoadFromJson(jsonText);
        }

        public LoadResult LoadFromJson(string jsonText)
        {
            LoadResult result = new LoadResult();

            if (string.IsNullOrWhiteSpace(jsonText))
            {
                result.Warnings.Add("JSON input is empty.");
                return result;
            }

            List<RawOrderData> rawOrders = null;
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                rawOrders = serializer.Deserialize<List<RawOrderData>>(jsonText);
            }
            catch (Exception ex)
            {
                result.Warnings.Add("Invalid JSON format: " + ex.Message);
                return result;
            }

            if (rawOrders == null || rawOrders.Count == 0)
            {
                result.Warnings.Add("No orders found in JSON.");
                return result;
            }

            for (int i = 0; i < rawOrders.Count; i++)
            {
                RawOrderData raw = rawOrders[i];
                if (raw == null)
                {
                    result.Warnings.Add("Order at index " + i + " was null and skipped.");
                    continue;
                }

                string idLabel = string.IsNullOrWhiteSpace(raw.OrderId) ? "(index " + i + ")" : raw.OrderId;

                if (string.IsNullOrWhiteSpace(raw.OrderId))
                {
                    result.Warnings.Add("Skipped order " + idLabel + ": missing OrderId.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(raw.CustomerName))
                {
                    result.Warnings.Add("Skipped order " + idLabel + ": missing CustomerName.");
                    continue;
                }

                DateTime parsedDate;
                if (string.IsNullOrWhiteSpace(raw.OrderDate) ||
                    !DateTime.TryParse(raw.OrderDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate))
                {
                    result.Warnings.Add("Skipped order " + idLabel + ": invalid or missing OrderDate.");
                    continue;
                }

                if (raw.Items == null || raw.Items.Count == 0)
                {
                    result.Warnings.Add("Skipped order " + idLabel + ": no items in order.");
                    continue;
                }

                Order cleanOrder = new Order();
                cleanOrder.OrderId = raw.OrderId.Trim();
                cleanOrder.CustomerName = raw.CustomerName.Trim();
                cleanOrder.CustomerTier = string.IsNullOrWhiteSpace(raw.CustomerTier) ? "Standard" : raw.CustomerTier.Trim();
                cleanOrder.PromoCode = string.IsNullOrWhiteSpace(raw.PromoCode) ? "" : raw.PromoCode.Trim();
                cleanOrder.OrderDate = parsedDate;

                foreach (RawOrderItemData rawItem in raw.Items)
                {
                    if (rawItem == null)
                    {
                        result.Warnings.Add("Order " + idLabel + ": skipped a null item.");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(rawItem.ProductName))
                    {
                        result.Warnings.Add("Order " + idLabel + ": skipped item with missing ProductName.");
                        continue;
                    }

                    if (!rawItem.Quantity.HasValue || rawItem.Quantity.Value <= 0)
                    {
                        result.Warnings.Add("Order " + idLabel + ": skipped '" + rawItem.ProductName + "' due to invalid quantity.");
                        continue;
                    }

                    if (!rawItem.UnitPrice.HasValue || rawItem.UnitPrice.Value < 0)
                    {
                        result.Warnings.Add("Order " + idLabel + ": skipped '" + rawItem.ProductName + "' due to negative or missing price.");
                        continue;
                    }

                    OrderItem item = new OrderItem();
                    item.ProductName = rawItem.ProductName.Trim();
                    item.Quantity = rawItem.Quantity.Value;
                    item.UnitPrice = rawItem.UnitPrice.Value;
                    cleanOrder.Items.Add(item);
                }

                if (cleanOrder.Items.Count == 0)
                {
                    result.Warnings.Add("Skipped order " + idLabel + ": all items were invalid.");
                    continue;
                }

                result.Orders.Add(cleanOrder);
            }

            return result;
        }
    }
}
