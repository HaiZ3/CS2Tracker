using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace CS2Tracker_Models
{
    public class SkinCatalog
    {
        public int Id { get; set; }
        [Required]
        public required string Name { get; set; }
    }
}
