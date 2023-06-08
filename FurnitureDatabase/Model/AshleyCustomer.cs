using System;
using System.Collections.Generic;

namespace FurnitureDatabase.Model
{
    public class AshleyCustomer : BaseDTO
    {
        public string Customer { get; set; }
        public string Pwd { get; set; }
        public string Email { get; set; }

        public DateTime? UpdatedRecord { get; set; }
        public DateTime? UpdatedSync { get; set; }

        public string ComplexSku { get; set; }
        public string Phone { get; set; }
        public string DirectKey { get; set; }
    }
}
