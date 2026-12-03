using System;
using System.Collections.Generic;
using ProcessOrders.Models;

namespace ProcessOrders.Services
{
    public class OrderPricingService
    {
        public void ApplyPricingRules(List<Order> orders)
        {
            if (orders == null)
            {
                return;
            }

            foreach (Order order in orders)
            {
                CalculateOrderTotals(order);
            }
        }

        public void CalculateOrderTotals(Order order)
        {
            if (order == null)
            {
                return;
            }

            decimal subtotal = 0m;
            decimal bulkDiscount = 0m;
            List<string> rulesApplied = new List<string>();

            foreach (OrderItem item in order.Items)
            {
                decimal lineTotal = item.LineTotal;
                subtotal += lineTotal;

                // Rule 1: 10% off any item with quantity of 5 or more
                if (item.Quantity >= 5)
                {
                    bulkDiscount += lineTotal * 0.10m;
                }
            }

            decimal totalDiscount = 0m;

            if (bulkDiscount > 0m)
            {
                totalDiscount += bulkDiscount;
                rulesApplied.Add("Bulk Qty 10%");
            }

            // Rule 2: VIP customers get 10% off the order subtotal
            if (string.Equals(order.CustomerTier, "VIP", StringComparison.OrdinalIgnoreCase))
            {
                totalDiscount += subtotal * 0.10m;
                rulesApplied.Add("VIP 10%");
            }

            // Rule 3: Large order tier (5% off orders of $250+) or SAVE20 promo code ($20 off orders of $100+)
            if (string.Equals(order.PromoCode, "SAVE20", StringComparison.OrdinalIgnoreCase) && subtotal >= 100m)
            {
                totalDiscount += 20m;
                rulesApplied.Add("Promo SAVE20 ($20)");
            }
            else if (subtotal >= 250m)
            {
                totalDiscount += subtotal * 0.05m;
                rulesApplied.Add("Order $250+ (5%)");
            }

            // Make sure discount never goes above the subtotal
            if (totalDiscount > subtotal)
            {
                totalDiscount = subtotal;
            }

            order.Subtotal = Math.Round(subtotal, 2);
            order.DiscountAmount = Math.Round(totalDiscount, 2);
            order.FinalTotal = Math.Round(order.Subtotal - order.DiscountAmount, 2);
            order.AppliedRules = rulesApplied.Count > 0 ? string.Join(", ", rulesApplied) : "None";
        }
    }
}
