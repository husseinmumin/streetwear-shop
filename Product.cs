using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Webbshoppen
{
    public class Product
    {
        public int ProductID { get; set; } // PK
        public string Name { get; set; } 
        public decimal Price { get; set; } // decimal(10,2)
        public string Description { get; set; } 
        public int StockQuantity { get; set; } // Foreign Keys
        public int CategoryID { get; set; } // FK
       public Category Category { get; set; } // Navigation property
       public int SupplierID { get; set; } // FK
       public Supplier Supplier { get; set; } // Navigation property // Navigation property
      public ICollection<OrderLine> OrderLines { get; set; }
    }
}
