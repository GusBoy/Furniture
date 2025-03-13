using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureService
{
    public class UnException : Exception
    {
        public UnException(string message) : base(message)
        {
        }
    }
}
