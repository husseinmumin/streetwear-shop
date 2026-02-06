using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Webbshoppen
{
    public class Customer
    {
        public int CustomerID { get; set; } // PK
        public string Name { get; set; } 
        public string Address { get; set; } 
        public string City { get; set; } 
        public string Country { get; set; } public string 
        Phone { get; set; } public string 
        Email { get; set; } public int 
        Age { get; set; } 
       public ICollection<Order> Orders { get; set; }
    }
}
