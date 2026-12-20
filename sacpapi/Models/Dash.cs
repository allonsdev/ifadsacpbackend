using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sacpapi.Models
{
    [Keyless]
    public class Dash
    {

       // VERY IMPORTANT
    
            public string Activity { get; set; }
            public int Achievement { get; set; }
            public int Target { get; set; }
        
    }
}
