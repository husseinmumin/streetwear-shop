using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Webbshoppen
{
    public class Supplier
    {
        public int SupplierID { get; set; }
    
        public string Name { get; set; } 
        public string City { get; set; } 
                                                                          
        public ICollection<Product> Products { get; set; } //genväg 
    }
}
