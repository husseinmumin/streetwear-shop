using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Webbshoppen
{
    public class Order
    {
        public int OrderID { get; set; } 
                                        
        public int CustomerID { get; set; } 
        public DateTime Date { get; set; } 
        public string ShippingOption { get; set; } public string 
        PaymentMethod { get; set; } 
        public Customer Customer { get; set; } 
        public ICollection<OrderLine> OrderLines { get; set; } 
    }
}
