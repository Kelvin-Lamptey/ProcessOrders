using System;
using System.Collections.Generic;

namespace ProcessOrders.Models
{
    public class Order
    {
        public string OrderId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerTier { get; set; }
        public string PromoCode { get; set; }
        public DateTime OrderDate { get; set; }
        public List<OrderItem> Items { get; set; }

        // Calculated fields
        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalTotal { get; set; }
        public string AppliedRules { get; set; }

        public Order()
        {
            Items = new List<OrderItem>();
            CustomerTier = "Standard";
            PromoCode = "";
            AppliedRules = "None";
        }
    }
}
